using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Security.Claims;
using System.Security.Cryptography;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ExecutionVideoController : ControllerBase
    {
        private const long MaximumVideoSizeBytes =
            500L * 1024 * 1024;

        private readonly IDocumentRepository _documentRepository;
        private readonly IS3Storage _s3Storage;
        private readonly ILocalStorage _localStorage;
        private readonly S3Options _s3Options;
        private readonly ILogger<ExecutionVideoController> _logger;

        private readonly IExecutionVideoRepository _executionVideoRepository;
        private readonly IConfiguration _configuration;

        public ExecutionVideoController(
            IDocumentRepository documentRepository,
            IExecutionVideoRepository executionVideoRepository,
            IS3Storage s3Storage,
            ILocalStorage localStorage,
            IOptions<S3Options> s3Options,
            IConfiguration configuration,
            ILogger<ExecutionVideoController> logger)
        {
            _documentRepository = documentRepository;
            _executionVideoRepository = executionVideoRepository;
            _s3Storage = s3Storage;
            _localStorage = localStorage;
            _s3Options = s3Options.Value;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost]
        [RequestSizeLimit(MaximumVideoSizeBytes)]
        public async Task<IActionResult> Upload(
            [FromForm] ExecutionVideoUploadRequest request)
        {
            if (request == null ||
                request.ExecutionId <= 0 ||
                request.LoginUserId <= 0 ||
                request.File == null ||
                request.File.Length <= 0 ||
                request.File.Length > MaximumVideoSizeBytes)
            {
                return BadRequest("Invalid execution video upload.");
            }

            if (!string.Equals(
                Path.GetExtension(request.File.FileName),
                ".mp4",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest("Only MP4 videos are supported.");
            }

            if (request.TestCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "A valid TestCaseAssignmentId is required.");
            }

            try
            {
                var documentTypeId = _configuration.GetValue<int>(
                    "ExecutionVideoDocument:DocumentTypeId");

                var contentTypeId = _configuration.GetValue<int>(
                    "ExecutionVideoDocument:ContentTypeId");

                if (documentTypeId <= 0 || contentTypeId <= 0)
                {
                    throw new InvalidOperationException(
                        "ExecutionVideoDocument configuration is invalid.");
                }

                string sha256Hash;

                using (var sha256 = SHA256.Create())
                await using (var hashStream = request.File.OpenReadStream())
                {
                    sha256Hash = Convert.ToHexString(
                        await sha256.ComputeHashAsync(
                            hashStream,
                            HttpContext.RequestAborted));
                }

                var fileName =
                    $"{DateTime.UtcNow:yyyyMMdd_HHmmssfff}_" +
                    $"{Guid.NewGuid():N}.mp4";

                var objectKey =
                    $"AUTM/ExecutionVideo/" +
                    $"{request.ExecutionId}/" +
                    $"{request.LoginUserId}/" +
                    fileName;

                string storagePath;
                string storageProvider;
                string bucketName;

                await using (var stream = request.File.OpenReadStream())
                {
                    if (_s3Options.Enabled)
                    {
                        if (string.IsNullOrWhiteSpace(_s3Options.BucketName))
                        {
                            throw new InvalidOperationException(
                                "S3 bucket is not configured.");
                        }

                        storagePath = await _s3Storage.UploadStreamAsync(
                            stream,
                            objectKey,
                            "video/mp4",
                            null,
                            HttpContext.RequestAborted);

                        storageProvider = "S3";
                        bucketName = _s3Options.BucketName;
                    }
                    else
                    {
                        storagePath = await _localStorage.UploadStreamAsync(
                            stream,
                            objectKey,
                            HttpContext.RequestAborted);

                        storageProvider = "Local";
                        bucketName = "Local";
                    }
                }

                var documentId = await _documentRepository.InsertAsync(
                    new CreateDocumentRequest
                    {
                        DocumentTypeId = documentTypeId,
                        OriginalFileName = fileName,
                        ContentTypeId = contentTypeId,
                        FileExtension = ".mp4",
                        FileSizeBytes = request.File.Length,
                        StorageProvider = storageProvider,
                        BucketName = bucketName,
                        StoragePath = storagePath,
                        VersionId = null,
                        Sha256Hash = sha256Hash,
                        UploadStatusId = 1,
                        CreatedBy = Guid.Empty
                    });

                var executionVideoId =
                    await _executionVideoRepository.InsertAsync(
                        new ExecutionVideo
                        {
                            ExecutionId = request.ExecutionId,
                            TestCaseAssignmentId =
                                request.TestCaseAssignmentId,
                            LoginUserId = request.LoginUserId,
                            DocumentId = documentId,
                            Caption = "Execution Recording",
                            IsActive = true,
                            CreatedBy = null
                        });

                return Ok(new
                {
                    ExecutionVideoId = executionVideoId,
                    DocumentId = documentId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Execution video upload failed. ExecutionId={ExecutionId}",
                    request.ExecutionId);

                return StatusCode(
                    500,
                    "Failed to upload execution video.");
            }
        }

        /*
            * GET:
            * api/ExecutionVideo/{executionVideoId}
            *
            * Retrieves an execution recording.
            *
            * Supports:
            * - Local storage
            * - AWS S3
            * - Assignment authorization
            * - Admin authorization
            * - HTTP range requests
        */
        [HttpGet("{executionVideoId:int}")]
        public async Task<IActionResult> GetVideo(int executionVideoId)
        {
            if (executionVideoId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionVideoId is required.");
            }

            var userIdClaim =
                User.FindFirst("UserGuid")?.Value
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable.");
            }

            try
            {
                var canViewAll = User.IsInRole("Admin");

                /*
                 * Resolve video metadata.
                 *
                 * The stored procedure enforces
                 * assignment ownership and Admin access.
                 */
                var video =
                    await _executionVideoRepository.GetContentAsync(
                        executionVideoId,
                        userId,
                        canViewAll);

                if (video == null)
                {
                    return NotFound(
                        "The video was not found or is not accessible.");
                }

                if (string.IsNullOrWhiteSpace(video.StoragePath))
                {
                    return NotFound(
                        "The video file is unavailable.");
                }

                /*
                 * Resolve storage provider from Document.
                 *
                 * Do not use S3:Enabled here.
                 * Existing recordings may use either provider.
                 */
                byte[] videoBytes;

                if (string.Equals(
                    video.StorageProvider,
                    "Local",
                    StringComparison.OrdinalIgnoreCase))
                {
                    videoBytes =
                        await _localStorage.DownloadBytesAsync(
                            video.StoragePath,
                            HttpContext.RequestAborted);
                }
                else if (string.Equals(
                    video.StorageProvider,
                    "S3",
                    StringComparison.OrdinalIgnoreCase))
                {
                    var result =
                        await _s3Storage.DownloadBytesAsync(
                            key: video.StoragePath,
                            versionId: video.VersionId,
                            bucketOverride: video.BucketName,
                            ct: HttpContext.RequestAborted);

                    videoBytes = result.Data;
                }
                else
                {
                    _logger.LogWarning(
                        "Unsupported video storage provider. " +
                        "ExecutionVideoId={ExecutionVideoId}, " +
                        "StorageProvider={StorageProvider}",
                        executionVideoId,
                        video.StorageProvider);

                    return StatusCode(
                        500,
                        "Unsupported video storage provider.");
                }

                /*
                 * Return MP4 with HTTP range support.
                 *
                 * Enables browser playback and seeking.
                 */
                return File(
                    fileContents: videoBytes,
                    contentType: "video/mp4",
                    enableRangeProcessing: true);
            }
            catch (FileNotFoundException)
            {
                return NotFound(
                    "The video file is unavailable.");
            }
            catch (DirectoryNotFoundException)
            {
                return NotFound(
                    "The video file is unavailable.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving execution video. " +
                    "ExecutionVideoId={ExecutionVideoId}",
                    executionVideoId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while loading the video.");
            }
        }

        [HttpGet("execution/{executionId:int}")]
        public async Task<IActionResult> GetByExecutionId(
            int executionId)
        {
            if (executionId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionId is required.");
            }

            var userIdClaim =
                User.FindFirst("UserGuid")?.Value
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable.");
            }

            try
            {
                var videos =
                    await _executionVideoRepository.GetByExecutionIdAsync(
                        executionId,
                        userId,
                        User.IsInRole("Admin"));

                return Ok(videos);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve execution videos. " +
                    "ExecutionId={ExecutionId}",
                    executionId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while retrieving execution videos.");
            }
        }

        [HttpGet("execution/{executionId:int}/count")]
        public async Task<IActionResult> GetCountByExecutionId(
            int executionId)
        {
            if (executionId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionId is required.");
            }

            var userIdClaim =
                User.FindFirst("UserGuid")?.Value
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable.");
            }

            try
            {
                var count =
                    await _executionVideoRepository.GetCountByExecutionIdAsync(
                        executionId,
                        userId,
                        User.IsInRole("Admin"));

                return Ok(new
                {
                    Count = count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve execution video count. ExecutionId={ExecutionId}",
                    executionId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while retrieving execution video count.");
            }
        }
    }
}
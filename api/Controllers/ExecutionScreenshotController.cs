using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Security.Cryptography;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ExecutionScreenshotController : ControllerBase
    {
        private const long MaximumFileSizeBytes =
            10 * 1024 * 1024;

        private static readonly HashSet<string>
            AllowedContentTypes =
                new(
                    StringComparer.OrdinalIgnoreCase)
                {
                    "image/png"
                };

        private readonly IExecutionScreenshotRepository
            _executionScreenshotRepository;

        private readonly IDocumentRepository _documentRepository;

        private readonly IS3Storage
            _s3Storage;

        private readonly ILocalStorage _localStorage;

        private readonly S3Options
            _s3Options;

        private readonly IConfiguration
            _configuration;

        private readonly ILogger<ExecutionScreenshotController>
            _logger;

        private readonly ExecutionScreenshotDocumentOptions
            _documentOptions;

        public ExecutionScreenshotController(
            IExecutionScreenshotRepository executionScreenshotRepository,
            IDocumentRepository documentRepository,
            IS3Storage s3Storage,
            ILocalStorage localStorage,
            IOptions<S3Options> s3Options,
            IConfiguration configuration,
            IOptions<ExecutionScreenshotDocumentOptions> documentOptions,
            ILogger<ExecutionScreenshotController> logger)
        {
            _executionScreenshotRepository =
                executionScreenshotRepository;

            _documentRepository =
                documentRepository;

            _s3Storage =
                s3Storage;

            _localStorage = localStorage;

            _s3Options =
                s3Options.Value;

            _documentOptions =
                documentOptions.Value;

            _configuration =
                configuration;

            _logger =
                logger;
        }

        [HttpPost]
        [RequestSizeLimit(MaximumFileSizeBytes)]
        public async Task<IActionResult> Upload(
            [FromForm] ExecutionScreenshotUploadRequest request)
        {
            if (request == null)
            {
                return BadRequest(
                    "Screenshot upload request is required.");
            }

            if (request.ExecutionId <= 0)
            {
                return BadRequest(
                    "ExecutionId must be valid.");
            }

            if (request.TestCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId must be valid.");
            }

            if (request.ExecutionTestCaseId.HasValue &&
                request.ExecutionTestCaseId.Value <= 0)
            {
                return BadRequest(
                    "ExecutionTestCaseId must be greater than zero.");
            }

            if (request.WorkflowLeaseToken.HasValue &&
                request.WorkflowLeaseToken.Value == Guid.Empty)
            {
                return BadRequest(
                    "WorkflowLeaseToken is invalid.");
            }

            if (request.File == null || request.File.Length <= 0)
            {
                return BadRequest(
                    "Screenshot file is required.");
            }

            if (request.File.Length > MaximumFileSizeBytes)
            {
                return BadRequest(
                    "Screenshot file cannot exceed 10 MB.");
            }

            if (!AllowedContentTypes.Contains(request.File.ContentType))
            {
                return BadRequest(
                    "Only PNG screenshots are supported.");
            }

            var extension = Path.GetExtension(request.File.FileName);

            if (!string.Equals(
                extension,
                ".png",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(
                    "Screenshot file must use the .png extension.");
            }

            try
            {
                var isValidExecutionContext =
                    await _executionScreenshotRepository
                        .ValidateExecutionContextAsync(
                            request.ExecutionId,
                            request.TestCaseAssignmentId,
                            request.ExecutionTestCaseId,
                            request.WorkflowLeaseToken,
                            request.TestCaseExecutionLogId);

                if (!isValidExecutionContext)
                {
                    return Conflict(
                        "Execution context is invalid or workflow ownership has expired.");
                }

                string sha256Hash;

                using (var sha256 = SHA256.Create())
                await using (var hashStream = request.File.OpenReadStream())
                {
                    var hashBytes = await sha256.ComputeHashAsync(
                        hashStream,
                        HttpContext.RequestAborted);

                    sha256Hash = Convert.ToHexString(hashBytes);
                }

                /*
                 * Build a safe physical filename.
                 */
                var safeCaption = SanitizeFileNamePart(request.Caption);

                var fileName =
                    $"{DateTime.UtcNow:yyyyMMdd_HHmmssfff}_" +
                    $"{Guid.NewGuid():N}_" +
                    $"{safeCaption}.png";

                /*
                 * Build screenshot storage key.
                 *
                 * Both S3 and local storage use the same
                 * logical directory structure.
                 */
                var screenshotPrefix =
                    _s3Options.SubBucketNameExecutionScreenshot;

                if (string.IsNullOrWhiteSpace(screenshotPrefix))
                {
                    throw new InvalidOperationException(
                        "S3:SubBucketNameExecutionScreenshot " +
                        "is not configured.");
                }

                var executionTestCaseFolder =
                    request.ExecutionTestCaseId.HasValue
                        ? request.ExecutionTestCaseId.Value.ToString()
                        : "standalone";

                var objectKey =
                    $"{screenshotPrefix.Trim('/')}/" +
                    $"{request.ExecutionId}/" +
                    $"{executionTestCaseFolder}/" +
                    $"{request.TestCaseAssignmentId}/" +
                    fileName;

                /*
                 * Select storage provider based on S3:Enabled.
                 */
                string storagePath;
                string storageProvider;
                string bucketName;

                await using (var uploadStream = request.File.OpenReadStream())
                {
                    if (_s3Options.Enabled)
                    {
                        /*
                         * AWS S3 storage.
                         */
                        if (string.IsNullOrWhiteSpace(_s3Options.BucketName))
                        {
                            throw new InvalidOperationException(
                                "S3:BucketName is not configured.");
                        }

                        storagePath = await _s3Storage.UploadStreamAsync(
                            uploadStream,
                            objectKey,
                            "image/png",
                            null,
                            HttpContext.RequestAborted);

                        storageProvider = "S3";
                        bucketName = _s3Options.BucketName;
                    }
                    else
                    {
                        /*
                         * Local filesystem storage.
                         */
                        storagePath = await _localStorage.UploadStreamAsync(
                            uploadStream,
                            objectKey,
                            HttpContext.RequestAborted);

                        storageProvider = "Local";
                        bucketName = "Local";
                    }
                }

                /*
                 * Insert storage metadata into aut.Document.
                 *
                 * Supports both S3 and local storage.
                 */
                var documentId = await _documentRepository.InsertAsync(
                    new CreateDocumentRequest
                    {
                        DocumentTypeId =
                            _documentOptions.DocumentTypeId,

                        OriginalFileName =
                            fileName,

                        ContentTypeId =
                            _documentOptions.ContentTypeId,

                        FileExtension =
                            ".png",

                        FileSizeBytes =
                            request.File.Length,

                        StorageProvider =
                            storageProvider,

                        BucketName =
                            bucketName,

                        StoragePath =
                            storagePath,

                        VersionId =
                            null,

                        Sha256Hash =
                            sha256Hash,

                        UploadStatusId =
                            1,

                        /*
                         * TestRunner service-token execution
                         * does not represent a normal interactive
                         * Portal user.
                         *
                         * ExecutionScreenshot.CreatedBy itself
                         * is derived from aut.Execution.
                         */
                        CreatedBy =
                            Guid.Empty
                    });

                var executionScreenshotId =
                    await _executionScreenshotRepository.InsertAsync(
                        new ExecutionScreenshot
                        {
                            ExecutionId =
                                request.ExecutionId,

                            ExecutionTestCaseId =
                                request.ExecutionTestCaseId,

                            TestCaseAssignmentId =
                                request.TestCaseAssignmentId,

                            WorkflowLeaseToken =
                                request.WorkflowLeaseToken,

                            TestCaseExecutionLogId =
                                request.TestCaseExecutionLogId,

                            DocumentId =
                                documentId,

                            Caption =
                                request.Caption,

                            IsActive =
                                true
                        });

                return Ok(
                    new
                    {
                        ExecutionScreenshotId =
                            executionScreenshotId,

                        DocumentId =
                            documentId
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to upload execution screenshot. " +
                    "ExecutionId={ExecutionId}, " +
                    "TestCaseAssignmentId={TestCaseAssignmentId}, " +
                    "TestCaseExecutionLogId={TestCaseExecutionLogId}",
                    request.ExecutionId,
                    request.TestCaseAssignmentId,
                    request.TestCaseExecutionLogId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to upload execution screenshot.");
            }
        }

        private int GetRequiredConfigurationInt(
            string configurationKey)
        {
            var value =
                _configuration
                    .GetValue<int?>(
                        configurationKey);

            if (
                !value.HasValue ||
                value.Value <= 0
            )
            {
                throw new InvalidOperationException(
                    $"{configurationKey} is not configured.");
            }

            return value.Value;
        }

        private static string SanitizeFileNamePart(
            string? value)
        {
            var candidate =
                string.IsNullOrWhiteSpace(value)
                    ? "Screenshot"
                    : value.Trim();

            foreach (
                var invalidCharacter in
                Path.GetInvalidFileNameChars()
            )
            {
                candidate =
                    candidate.Replace(
                        invalidCharacter,
                        '-');
            }

            candidate =
                candidate.Replace(
                    ' ',
                    '-');

            if (candidate.Length > 100)
            {
                candidate =
                    candidate[..100];
            }

            return candidate;
        }
    }
}
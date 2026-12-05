using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Security.Cryptography;
using System.Text.Json;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TestSuiteController : ControllerBase
    {
        private readonly ITestSuiteRepository _testSuiteRepository;
        private readonly ILogger<TestSuiteController> _logger;
        private readonly IConfiguration _configuration;
        private readonly TestSuiteSettings _testSuiteSettings;
        private readonly AutomationAPI.Repositories.Interfaces.IDocumentRepository _documentRepository;
        private readonly S3Options _s3opt;
        private readonly IS3Storage _s3Storage;
        private readonly RabbitMqOptions _rbopt;
        private readonly INotificationService _notificationService;

        private readonly IRabbitMqClient _rmq;

        public TestSuiteController(
            IOptions<TestSuiteSettings> testSuiteOptions,
            IOptions<S3Options> s3opt,
            ITestSuiteRepository testSuiteRepository,
            IConfiguration configuration,
            ILogger<TestSuiteController> logger,
            AutomationAPI.Repositories.Interfaces.IDocumentRepository documentRepository,
            IOptions<RabbitMqOptions> rbopt,
            IRabbitMqClient rmq,
            INotificationService notificationService,
            IS3Storage s3Storage)
        {
            _testSuiteSettings = testSuiteOptions.Value;
            _testSuiteRepository = testSuiteRepository;
            _configuration = configuration;
            _logger = logger;
            _documentRepository = documentRepository;
            _s3Storage = s3Storage;
            _s3opt = s3opt.Value;
            _rmq = rmq;
            _rbopt = rbopt.Value;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var testSuites = await _testSuiteRepository.GetAllAsync();

                return Ok(testSuites);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading testSuites.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading testSuites.");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var testSuite = await _testSuiteRepository.GetByIdAsync(id);

                if (testSuite == null)
                {
                    return NotFound();
                }

                return Ok(testSuite);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading testSuite {TestSuiteId}",
                    id);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading the testSuite.");
            }
        }

        [HttpPost("upload")]
        public async Task<IActionResult> Upload(
            [FromForm] TestSuiteUploadRequest request)
        {
            try
            {
                if (request.File == null ||
                    request.File.Length == 0)
                {
                    return BadRequest(
                        "A zip file is required.");
                }

                if (!Path.GetExtension(request.File.FileName)
                        .Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(
                        "Only .zip files are allowed.");
                }

                string sha256Hash;

                using (var sha256 = SHA256.Create())
                await using (var stream = request.File.OpenReadStream())
                {
                    var hashBytes =
                        await sha256.ComputeHashAsync(stream);

                    sha256Hash =
                        Convert.ToHexString(hashBytes);
                }

                string storagePath;
                string storageType;

                var s3Enabled =
                    _configuration.GetValue<bool>(
                        "S3:Enabled");

                if (s3Enabled)
                {
                    try
                    {
                        var prefix =
                            (_s3opt.SubBucketNameIncomingTestSuite ?? string.Empty)
                                .Trim('/');

                        var objectKey =
                            string.IsNullOrEmpty(prefix)
                                ? $"{Guid.NewGuid():N}_{request.File.FileName}"
                                : $"{prefix}/{Guid.NewGuid():N}_{request.File.FileName}";

                        var metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["x-amz-meta-testsuite-name"] = request.TestSuiteName,
                            ["x-amz-meta-version"] = request.Version,
                            ["x-amz-meta-original-file-name"] = request.File.FileName,
                            ["x-amz-meta-content-sha256"] = sha256Hash,
                            ["x-amz-meta-uploaded-by"] = request.UserGuid.ToString(),
                            ["x-amz-meta-uploaded-on"] = DateTime.UtcNow.ToString("O")
                        };

                        await using var stream =
                            request.File.OpenReadStream();

                        storagePath =
                            await _s3Storage.UploadStreamAsync(
                                stream,
                                objectKey,
                                request.File.ContentType ?? "application/zip",
                                metadata,
                                HttpContext.RequestAborted);

                        storageType = "S3";

                        _logger.LogInformation(
                            "TestSuite uploaded to S3. ObjectKey={ObjectKey}",
                            storagePath);
                    }
                    catch (Exception s3Ex)
                    {
                        _logger.LogError(
                            s3Ex,
                            "S3 upload failed. Falling back to file system.");

                        storagePath =
                            await SaveToFileSystemAsync(
                                request.File);

                        storageType =
                            "FileSystem";
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "S3 disabled. Saving to file system.");

                    storagePath =
                        await SaveToFileSystemAsync(
                            request.File);

                    storageType =
                        "FileSystem";
                }

                var documentId =
                    await _documentRepository.InsertAsync(
                        new AutomationAPI.Repositories.Models.CreateDocumentRequest
                        {
                            DocumentTypeId = 1, // TestSuite ZIP
                            OriginalFileName = request.File.FileName,
                            ContentTypeId = 1,  // application/zip
                            FileExtension = ".zip",
                            FileSizeBytes = request.File.Length,
                            StorageProvider = storageType,
                            BucketName =
                                storageType == "S3"
                                    ? _configuration["S3:BucketName"] ?? string.Empty
                                    : string.Empty,
                            StoragePath = storagePath,
                            VersionId = null,
                            Sha256Hash = sha256Hash,
                            UploadStatusId = 1, // Uploaded
                            CreatedBy = request.UserGuid
                        });

                var testSuiteId =
                    await _testSuiteRepository.CreateAsync(
                        request.TestSuiteName,
                        request.Version,
                        request.ReleaseNotes,
                        request.UserGuid,
                        documentId);

                return Ok(new
                {
                    TestSuiteId = testSuiteId,
                    FileName = request.File.FileName,
                    StorageType = storageType,
                    StoragePath = storagePath,
                    Sha256Hash = sha256Hash
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error uploading testSuite.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while uploading the testSuite.");
            }
        }

        [HttpPost("{id}/approve")]
        public async Task<IActionResult> Approve(
            int id,
            [FromBody] ApproveTestSuiteRequest request)
        {
            try
            {
                await _testSuiteRepository.ApproveAsync(
                    id,
                    request.UserGuid);

                var testSuite =
                    await _testSuiteRepository.GetByIdAsync(id);

                if (testSuite == null)
                {
                    return NotFound();
                }

                var message = new TestSuiteUploadedMessage
                {
                    MessageId = Guid.NewGuid(),
                    TestSuiteId = testSuite.TestSuiteId,
                    DocumentId = testSuite.DocumentId,
                    TestSuiteName = testSuite.TestSuiteName,
                    Version = testSuite.Version,
                    CreatedBy = request.UserGuid,
                    CreatedDateTime = DateTime.UtcNow
                };

                await RabbitMQPublisher.PublishTestSuiteUploadedAsync(
                    _rmq,
                    _rbopt.Exchange,
                    _rbopt.TestSuiteRoutingKey,
                    message,
                    HttpContext.RequestAborted);

                try
                {
                    var approvedDate =
                        DateTime.UtcNow;

                    await _notificationService.NotifyAsync(
                        new NotificationRequest
                        {
                            NotificationTypeCode =
                                "TEST_SUITE_APPROVED",

                            NotificationSourceTypeCode =
                                "TEST_SUITE",

                            SourceId =
                                testSuite.TestSuiteId,

                            Title =
                                "Test Suite Approved",

                            Message =
                                $"{testSuite.TestSuiteName} " +
                                $"{testSuite.Version} was approved.",

                            LinkUrl =
                                $"/test-suite-repository/" +
                                $"{testSuite.TestSuiteId}",

                            CreatedBy =
                                request.UserGuid,

                            EmailPayload =
                                new
                                {
                                    TestSuiteName =
                                        testSuite.TestSuiteName,

                                    Version =
                                        testSuite.Version,

                                    ApprovedBy =
                                        request.UserGuid.ToString(),

                                    ApprovedDate =
                                        approvedDate.ToString(
                                            "MM/dd/yyyy")
                                },

                            SendEmail = true,
                            SendInApp = true
                        },
                        HttpContext.RequestAborted);
                }
                catch (Exception notificationException)
                {
                    _logger.LogError(
                        notificationException,
                        "TestSuiteId {TestSuiteId} was approved, " +
                        "but one or more notifications could not be created.",
                        testSuite.TestSuiteId);
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error approving testSuite {TestSuiteId}",
                    id);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while approving the testSuite.");
            }
        }

        [HttpPost("{id}/reject")]
        public async Task<IActionResult> Reject(
            int id,
            [FromBody] RejectTestSuiteRequest request)
        {
            try
            {
                await _testSuiteRepository.RejectAsync(
                    id,
                    request.UserGuid);

                var testSuite =
                    await _testSuiteRepository.GetByIdAsync(id);

                if (testSuite == null)
                {
                    return NotFound();
                }

                try
                {
                    var rejectedDate =
                        DateTime.UtcNow;

                    await _notificationService.NotifyAsync(
                        new NotificationRequest
                        {
                            NotificationTypeCode =
                                "TEST_SUITE_REJECTED",

                            NotificationSourceTypeCode =
                                "TEST_SUITE",

                            SourceId =
                                testSuite.TestSuiteId,

                            Title =
                                "Test Suite Rejected",

                            Message =
                                $"{testSuite.TestSuiteName} " +
                                $"{testSuite.Version} was rejected.",

                            LinkUrl =
                                $"/test-suite-repository/" +
                                $"{testSuite.TestSuiteId}",

                            CreatedBy =
                                request.UserGuid,

                            EmailPayload =
                                new
                                {
                                    TestSuiteName =
                                        testSuite.TestSuiteName,

                                    Version =
                                        testSuite.Version,

                                    RejectedBy =
                                        request.UserGuid.ToString(),

                                    RejectedDate =
                                        rejectedDate.ToString(
                                            "MM/dd/yyyy")
                                },

                            SendEmail = true,
                            SendInApp = true
                        },
                        HttpContext.RequestAborted);
                }
                catch (Exception notificationException)
                {
                    _logger.LogError(
                        notificationException,
                        "TestSuiteId {TestSuiteId} was rejected, " +
                        "but one or more notifications could not be created.",
                        testSuite.TestSuiteId);
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error rejecting testSuite {TestSuiteId}",
                    id);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while rejecting the testSuite.");
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _testSuiteRepository.DeleteAsync(id);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting testSuite {TestSuiteId}",
                    id);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while deleting the testSuite.");
            }
        }


        [HttpPut("{id}/release-notes")]
        public async Task<IActionResult> UpdateReleaseNotes(
            int id,
            [FromBody] UpdateTestSuiteReleaseNotesRequest request)
        {
            try
            {
                await _testSuiteRepository.UpdateReleaseNotesAsync(
                    id,
                    request.ReleaseNotes);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating release notes for testSuite {TestSuiteId}",
                    id);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while updating release notes.");
            }
        }

        [HttpGet("statuses")]
        public async Task<IActionResult> GetStatuses()
        {
            var result =
                await _testSuiteRepository.GetStatusesAsync();

            return Ok(result);
        }

        private async Task<string>
            SaveToFileSystemAsync(
                IFormFile file)
        {
            var dropLocation =
                _configuration["TestSuiteSettings:DropLocation"];

            if (string.IsNullOrWhiteSpace(dropLocation))
            {
                throw new InvalidOperationException(
                    "TestSuite drop location is not configured.");
            }

            Directory.CreateDirectory(dropLocation);

            var fullPath =
                Path.Combine(
                    dropLocation,
                    file.FileName);

            if (System.IO.File.Exists(fullPath))
            {
                throw new InvalidOperationException(
                    $"The file '{file.FileName}' already exists.");
            }

            await using var stream =
                new FileStream(
                    fullPath,
                    FileMode.Create);

            await file.CopyToAsync(stream);

            _logger.LogInformation(
                "TestSuite saved to file system. Path={Path}",
                fullPath);

            return fullPath;
        }

    }
}
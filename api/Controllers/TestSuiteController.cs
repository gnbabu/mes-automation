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
        private readonly IDocumentRepository _documentRepository;
        private readonly S3Options _s3opt;
        private readonly IS3Storage _s3Storage;

        private readonly ILocalStorage _localStorage;
        private readonly RabbitMqOptions _rbopt;
        private readonly INotificationService _notificationService;

        private readonly IRabbitMqClient _rmq;

        public TestSuiteController(
            IOptions<TestSuiteSettings> testSuiteOptions,
            IOptions<S3Options> s3opt,
            ITestSuiteRepository testSuiteRepository,
            IConfiguration configuration,
            ILocalStorage localStorage,
            ILogger<TestSuiteController> logger,
            IDocumentRepository documentRepository,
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
            _localStorage = localStorage;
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

                /*
 * Build TestSuite storage key.
 *
 * Both S3 and local storage use the same
 * logical directory structure.
 */
                var prefix =
                    _s3opt.SubBucketNameIncomingTestSuite;

                if (string.IsNullOrWhiteSpace(prefix))
                {
                    throw new InvalidOperationException(
                        "S3:SubBucketNameIncomingTestSuite is not configured.");
                }

                var fileName =
                    $"{Guid.NewGuid():N}_{Path.GetFileName(request.File.FileName)}";

                var objectKey =
                    $"{prefix.Trim('/')}/{fileName}";

                /*
                 * Select storage provider based on S3:Enabled.
                 */
                string storagePath;
                string storageProvider;
                string bucketName;

                await using (var uploadStream = request.File.OpenReadStream())
                {
                    if (_s3opt.Enabled)
                    {
                        /*
                         * AWS S3 storage.
                         */
                        if (string.IsNullOrWhiteSpace(_s3opt.BucketName))
                        {
                            throw new InvalidOperationException(
                                "S3:BucketName is not configured.");
                        }

                        var metadata =
                            new Dictionary<string, string>(
                                StringComparer.OrdinalIgnoreCase)
                            {
                                ["x-amz-meta-testsuite-name"] =
                                    request.TestSuiteName,

                                ["x-amz-meta-version"] =
                                    request.Version,

                                ["x-amz-meta-original-file-name"] =
                                    request.File.FileName,

                                ["x-amz-meta-content-sha256"] =
                                    sha256Hash,

                                ["x-amz-meta-uploaded-by"] =
                                    request.UserGuid.ToString(),

                                ["x-amz-meta-uploaded-on"] =
                                    DateTime.UtcNow.ToString("O")
                            };

                        storagePath =
                            await _s3Storage.UploadStreamAsync(
                                uploadStream,
                                objectKey,
                                request.File.ContentType,
                                metadata,
                                HttpContext.RequestAborted);

                        storageProvider = "S3";
                        bucketName = _s3opt.BucketName;

                        _logger.LogInformation(
                            "TestSuite uploaded to S3. ObjectKey={ObjectKey}",
                            storagePath);
                    }
                    else
                    {
                        /*
                         * Local filesystem storage.
                         */
                        storagePath =
                            await _localStorage.UploadStreamAsync(
                                uploadStream,
                                objectKey,
                                HttpContext.RequestAborted);

                        storageProvider = "Local";
                        bucketName = "Local";

                        _logger.LogInformation(
                            "TestSuite uploaded to local storage. Path={Path}",
                            storagePath);
                    }
                }

                var documentId =
                    await _documentRepository.InsertAsync(
                        new CreateDocumentRequest
                        {
                            DocumentTypeId = 1,
                            OriginalFileName = request.File.FileName,
                            ContentTypeId = 1,
                            FileExtension = ".zip",
                            FileSizeBytes = request.File.Length,
                            StorageProvider = storageProvider,
                            BucketName = bucketName,
                            StoragePath = storagePath,
                            VersionId = null,
                            Sha256Hash = sha256Hash,
                            UploadStatusId = 1,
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
                    StorageType = storageProvider,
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
    }
}
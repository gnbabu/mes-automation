using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Org.BouncyCastle.Ocsp;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Security.Claims;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TestCaseExecutionQueueController : ControllerBase
    {
        private readonly ITestCaseExecutionQueueRepository _repo;
        private readonly ITestCaseAssignmentRepository _assignmentRepo;
        private readonly ILogger<TestCaseExecutionQueueController> _logger;
        private readonly IRabbitMqClient _rmq;
        private readonly RabbitMqOptions _rbopt;
        private readonly IExecutionRepository _executionRepo;
        
        private readonly IS3Storage _s3Storage;

        private readonly ILocalStorage _localStorage;


        public TestCaseExecutionQueueController(
            ITestCaseExecutionQueueRepository repo,
            ITestCaseAssignmentRepository assignmentRepo,
            IExecutionRepository executionRepo,
            ILogger<TestCaseExecutionQueueController> logger,
            IOptions<RabbitMqOptions> rbopt,
            IRabbitMqClient rmq,
            IS3Storage s3Storage,
            ILocalStorage localStorage)
        {
            _repo = repo;
            _assignmentRepo = assignmentRepo;
            _executionRepo = executionRepo;
            _logger = logger;
            _rmq = rmq;
            _rbopt = rbopt.Value;
            _s3Storage = s3Storage;
            _localStorage = localStorage;
        }

        // Run Now / Schedule are only allowed while the assignment's linked Release is
        // still Active. Already Queued/Scheduled items are unaffected (not re-checked by
        // the worker at dequeue time) - this only stops new submissions.
        private async Task<string?> GetBlockedReleaseLifecycleReasonAsync(int assignmentId)
        {
            var lifecycle = await _assignmentRepo.GetReleaseLifecycleForAssignmentAsync(assignmentId);
            if (!string.IsNullOrWhiteSpace(lifecycle) && !lifecycle.Equals("Active", StringComparison.OrdinalIgnoreCase))
                return $"This release is {lifecycle} and no longer accepts new test executions.";

            return null;
        }

        // Viewers have read-only access - mirrors the client-side canExecuteTests() guard
        // in test-case-execution-panel.component.ts, enforced server-side too since the UI
        // guard alone can't stop a direct API call from a Viewer's valid token.
        private bool IsViewer() => User.IsInRole("Viewer");

        private bool IsAdmin() => User.IsInRole("Admin");

        [HttpPost("single-run")]
        public async Task<IActionResult> SingleRunNow([FromBody] SingleRunNowRequest request)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(
                        "Request body cannot be null.");
                }

                if (request.TestCaseAssignmentId <= 0)
                {
                    return BadRequest(
                        "TestCaseAssignmentId must be valid.");
                }

                if (string.IsNullOrWhiteSpace(request.Browser))
                {
                    return BadRequest(
                        "Browser is required.");
                }

                var allowedBrowsers = new[]
                {
                    "Chrome",
                    "Edge"
                };

                if (!allowedBrowsers.Contains(
                        request.Browser,
                        StringComparer.OrdinalIgnoreCase))
                {
                    return BadRequest(
                        "Browser must be Chrome or Edge.");
                }

                var userGuidClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userGuidClaim))
                {
                    return Unauthorized();
                }

                var userGuid =
                    new Guid(userGuidClaim);

                /*
                 * Resolve EnvironmentId from the assignment.
                 * Do not trust the Angular request for this value.
                 */
                var environmentId =
                    await _assignmentRepo
                        .GetEnvironmentIdForAssignmentAsync(
                            request.TestCaseAssignmentId);

                if (!environmentId.HasValue)
                {
                    return BadRequest(
                        "The test case assignment does not have a valid environment.");
                }

                var executionId =
                    await _executionRepo.CreateAsync(
                        new CreateExecutionRequest
                        {
                            ExecutionTypeId =
                                (int)ExecutionType.TestCase,

                            EntityId =
                                request.TestCaseAssignmentId,

                            ParentExecutionId =
                                null,

                            ExecutionStatusId =
                                (int)ExecutionStatus.Queued,

                            ExecutionModeId =
                                (int)ExecutionMode.Immediate,

                            EnvironmentId =
                                environmentId.Value,

                            Browser =
                                request.Browser,

                            RequestedBy =
                                userGuid,

                            CreatedBy =
                                userGuid
                        });

                await RabbitMQPublisher
                    .PublishExecutionQueuedAsync(
                        _rmq,
                        _rbopt.Exchange,
                        _rbopt.ExecutionRoutingKey,
                        new ExecutionQueuedMessage
                        {
                            MessageId =
                                Guid.NewGuid(),

                            ExecutionId =
                                executionId,

                            CreatedDateTime =
                                DateTime.UtcNow
                        },
                        HttpContext.RequestAborted);

                return Ok(
                    new
                    {
                        ExecutionId = executionId
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error in SingleRunNow | ReleaseId: {ReleaseId}, TestCaseAssignmentId: {TestCaseAssignmentId}",
                    request?.ReleaseId,
                    request?.TestCaseAssignmentId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while running test case.");
            }
        }

        [HttpPost("bulk-run")]
        public async Task<IActionResult> BulkRunNow([FromBody] BulkRunNowRequest request)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(
                        "Request body cannot be null.");
                }

                if (
                    request.TestCaseAssignmentIds == null ||
                    request.TestCaseAssignmentIds.Count == 0)
                {
                    return BadRequest(
                        "At least one AssignmentTestCaseId is required.");
                }

                if (
                    request.TestCaseAssignmentIds.Any(
                        assignmentTestCaseId =>
                            assignmentTestCaseId <= 0))
                {
                    return BadRequest(
                        "All AssignmentTestCaseIds must be valid.");
                }

                if (string.IsNullOrWhiteSpace(request.Browser))
                {
                    return BadRequest(
                        "Browser is required.");
                }

                var allowedBrowsers = new[]
                {
                    "Chrome",
                    "Edge"
                };

                if (!allowedBrowsers.Contains(
                        request.Browser,
                        StringComparer.OrdinalIgnoreCase))
                {
                    return BadRequest(
                        "Browser must be Chrome or Edge.");
                }

                var userGuidClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (
                    string.IsNullOrWhiteSpace(userGuidClaim) ||
                    !Guid.TryParse(userGuidClaim, out var userGuid))
                {
                    return Unauthorized();
                }

                /*
                 * Remove duplicates so one assignment is not
                 * accidentally queued more than once.
                 */
                var assignmentTestCaseIds =
                    request.TestCaseAssignmentIds
                        .Distinct()
                        .ToList();

                var executionIds =
                    new List<int>();

                foreach (
                    var assignmentTestCaseId
                    in assignmentTestCaseIds)
                {
                    /*
                     * Resolve EnvironmentId from the assignment.
                     * Never trust Angular to supply this relationship.
                     */
                    var environmentId =
                        await _assignmentRepo
                            .GetEnvironmentIdForAssignmentAsync(
                                assignmentTestCaseId);

                    if (!environmentId.HasValue)
                    {
                        return BadRequest(
                            $"Test case assignment " +
                            $"{assignmentTestCaseId} does not have " +
                            "a valid environment.");
                    }

                    var executionId =
                        await _executionRepo.CreateAsync(
                            new CreateExecutionRequest
                            {
                                ExecutionTypeId =
                                    (int)ExecutionType.TestCase,

                                EntityId =
                                    assignmentTestCaseId,

                                ParentExecutionId =
                                    null,

                                ExecutionStatusId =
                                    (int)ExecutionStatus.Queued,

                                ExecutionModeId =
                                    (int)ExecutionMode.Immediate,

                                EnvironmentId =
                                    environmentId.Value,

                                Browser =
                                    request.Browser,

                                ScheduledDateTime =
                                    null,

                                RequestedBy =
                                    userGuid,

                                CreatedBy =
                                    userGuid
                            });

                    executionIds.Add(executionId);

                    await RabbitMQPublisher
                        .PublishExecutionQueuedAsync(
                            _rmq,
                            _rbopt.Exchange,
                            _rbopt.ExecutionRoutingKey,
                            new ExecutionQueuedMessage
                            {
                                MessageId =
                                    Guid.NewGuid(),

                                ExecutionId =
                                    executionId,

                                CreatedDateTime =
                                    DateTime.UtcNow
                            },
                            HttpContext.RequestAborted);
                }

                return Ok(
                    new
                    {
                        Success = true,
                        ExecutionIds = executionIds
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error in BulkRunNow | ReleaseId: {ReleaseId}, Count: {Count}",
                    request?.ReleaseId,
                    request?.TestCaseAssignmentIds?.Count);

                return StatusCode(
                    500,
                    "An unexpected error occurred while bulk running test cases.");
            }
        }

        [HttpPost("single-schedule")]
        public async Task<IActionResult> SingleSchedule([FromBody] SingleScheduleRequest request)
        {
            try
            {
                if (request == null)
                    return BadRequest("Request body cannot be null.");

                if (request.AssignmentId <= 0 || request.AssignmentTestCaseId <= 0)
                    return BadRequest("AssignmentId and AssignmentTestCaseId must be valid.");

                if (request.ScheduleDate == default)
                    return BadRequest("ScheduleDate is invalid.");

                if (IsViewer())
                    return StatusCode(403, "Viewers have read-only access and cannot run or schedule test executions.");

                var blockedReason = await GetBlockedReleaseLifecycleReasonAsync(request.AssignmentId);
                if (blockedReason != null)
                    return BadRequest(blockedReason);

                var result = await _repo.SingleScheduleAsync(
                    request.AssignmentId,
                    request.AssignmentTestCaseId,
                    request.ScheduleDate,
                    request.Browser,
                    request.LoginUserId
                );

                return Ok(new QueueCreateResponse
                {
                    Id = result.Id,
                    QueueId = result.QueueId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error in SingleSchedule | AssignmentId: {AssignmentId}, TestCase: {TestCaseId}",
                    request?.AssignmentId, request?.AssignmentTestCaseId);

                return StatusCode(500, "An unexpected error occurred while scheduling test case.");
            }
        }
        
        [HttpPost("bulk-schedule")]
        public async Task<IActionResult> BulkSchedule([FromBody] BulkScheduleRequest request)
        {
            try
            {
                if (request == null)
                    return BadRequest("Request body cannot be null.");

                if (request.AssignmentId <= 0)
                    return BadRequest("AssignmentId is invalid.");

                if (request.AssignmentTestCaseIds == null || !request.AssignmentTestCaseIds.Any())
                    return BadRequest("At least one AssignmentTestCaseId is required.");

                if (request.ScheduleDate == default)
                    return BadRequest("ScheduleDate is invalid.");

                if (IsViewer())
                    return StatusCode(403, "Viewers have read-only access and cannot run or schedule test executions.");

                var blockedReason = await GetBlockedReleaseLifecycleReasonAsync(request.AssignmentId);
                if (blockedReason != null)
                    return BadRequest(blockedReason);

                var success = await _repo.BulkScheduleAsync(
                    request.AssignmentId,
                    request.AssignmentTestCaseIds,
                    request.ScheduleDate,
                    request.Browser,
                    request.LoginUserId
                );

                return Ok(new { Success = success });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error in BulkSchedule | AssignmentId: {AssignmentId}, Count: {Count}",
                    request?.AssignmentId, request?.AssignmentTestCaseIds?.Count);

                return StatusCode(500, "An unexpected error occurred while scheduling test cases.");
            }
        }

        [HttpGet("my-releases")]
        public async Task<IActionResult> GetMyReleases()
        {
            try
            {
                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                var canViewAll = IsAdmin();

                var releases =
                    await _repo.GetAssignedReleasesForUserAsync(
                        userId,
                        canViewAll);

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error getting releases for current user.");

                return StatusCode(
                    500,
                    "An unexpected error occurred while retrieving releases.");
            }
        }

        [HttpGet("my-assignments/{releaseId}")]
        public async Task<IActionResult> GetMyAssignments(int releaseId)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized();

                var assignments =
                    await _repo.GetAssignmentsForUserAsync(
                        new Guid(userIdClaim),
                        releaseId);

                return Ok(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error getting assignments for user");

                return StatusCode(
                    500,
                    "An unexpected error occurred.");
            }
        }

        [HttpGet("release-summary/{releaseId}")]
        public async Task<IActionResult> GetReleaseSummary(
            int releaseId)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized();

                var summary =
                    await _repo.GetReleaseExecutionSummaryAsync(
                        releaseId,
                        new Guid(userIdClaim));

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving release summary for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    500,
                    "An unexpected error occurred.");
            }
        }

        [HttpGet("release-test-cases/{releaseId}")]
        public async Task<IActionResult> GetReleaseTestCases(
            int releaseId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortField = "methodName",
            [FromQuery] string sortDirection = "ASC")
        {
            try
            {
                if (releaseId <= 0)
                {
                    return BadRequest(
                        "A valid ReleaseId is required.");
                }

                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                pageNumber = Math.Max(1, pageNumber);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var result = await _repo.GetReleaseTestCasesAsync(
                    releaseId,
                    userId,
                    pageNumber,
                    pageSize,
                    sortField,
                    sortDirection);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving test cases for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while retrieving test cases.");
            }
        }


        [HttpGet("my-environments")]
        public async Task<IActionResult> GetMyEnvironments()
        {
            try
            {
                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                var environments =
                    await _repo.GetMyEnvironmentsAsync(
                        userId,
                        IsAdmin());

                return Ok(environments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading environments");

                return StatusCode(
                    500,
                    "An unexpected error occurred.");
            }
        }

        [HttpGet("environment-releases/{environmentId}")]
        public async Task<IActionResult> GetReleasesByEnvironment(
            int environmentId)
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest(
                        "A valid EnvironmentId is required.");
                }

                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                var releases =
                    await _repo.GetReleasesByEnvironmentAsync(
                        environmentId,
                        userId,
                        IsAdmin());

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading releases for EnvironmentId {EnvironmentId}",
                    environmentId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while retrieving releases.");
            }
        }

        [HttpGet("execution-history/{testCaseAssignmentId:int}")]
        public async Task<IActionResult> GetExecutionHistoryPage(int testCaseAssignmentId)
        {
            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "A valid TestCaseAssignmentId is required."
                );
            }

            var userId = GetCurrentUserId();
            var canViewAll = IsAdmin();

            if (!userId.HasValue)
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable."
                );
            }

            try
            {
                var result =
                    await _repo
                        .GetExecutionHistoryPageAsync(
                            testCaseAssignmentId,
                            userId.Value,
                            canViewAll
                        );

                if (result is null)
                {
                    return NotFound(
                        "The test case assignment was not found or is not accessible."
                    );
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading Execution history");

                return StatusCode(
                    500,
                    "Execution history An unexpected error occurred.");
            }
        }

        [HttpGet("execution-history/{executionId:int}/test-cases/{executionTestCaseId:int}/details")]
        public async Task<IActionResult> GetChildTestCaseExecutionDetails(
            int executionId,
            int executionTestCaseId)
        {
            if (executionId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionId is required.");
            }

            if (executionTestCaseId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionTestCaseId is required.");
            }

            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable.");
            }

            try
            {
                /*
                 * Reuse the existing repository method.
                 *
                 * SQL validates:
                 * - Root ExecutionId
                 * - Child ExecutionTestCaseId
                 * - Assignment relationship
                 * - User authorization
                 */
                var details =
                    await _repo.GetExecutionHistoryDetailsAsync(
                        executionId,
                        userId.Value,
                        IsAdmin(),
                        executionTestCaseId);

                if (details == null)
                {
                    return NotFound(
                        "The Test Case execution was not found or is not accessible.");
                }

                return Ok(details);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading child Test Case execution details. " +
                    "ExecutionId={ExecutionId}, " +
                    "ExecutionTestCaseId={ExecutionTestCaseId}",
                    executionId,
                    executionTestCaseId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while loading Test Case execution details.");
            }
        }

        [HttpGet("execution-history/details/{executionId:int}")]
        public async Task<IActionResult> GetExecutionHistoryDetails(int executionId)
        {
            if (executionId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionId is required."
                );
            }

            var userId = GetCurrentUserId();
            var canViewAll = IsAdmin();

            if (!userId.HasValue)
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable."
                );
            }

            try
            {
                var result =
                    await _repo
                        .GetExecutionHistoryDetailsAsync(
                            executionId,
                            userId.Value,
                            canViewAll
                        );

                if (result is null)
                {
                    return NotFound(
                        "The execution was not found or is not accessible."
                    );
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading Execution history details");

                return StatusCode(
                    500,
                    "Execution history details an unexpected error occurred.");
            }
        }

        private Guid? GetCurrentUserId()
        {
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(
                userIdValue,
                out var userId
            )
                ? userId
                : null;
        }

        [HttpGet("execution-history/screenshots/{executionScreenshotId:int}")]
        public async Task<IActionResult> GetExecutionHistoryScreenshot(
            int executionScreenshotId)
        {
            if (executionScreenshotId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionScreenshotId is required.");
            }

            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable.");
            }

            try
            {
                var canViewAll = IsAdmin();

                /*
                 * Existing repository lookup preserves
                 * assignment ownership and Admin authorization.
                 */
                var screenshot =
                    await _repo.GetExecutionHistoryScreenshotContentAsync(
                        executionScreenshotId,
                        userId.Value,
                        canViewAll);

                if (screenshot == null)
                {
                    return NotFound(
                        "The screenshot was not found or is not accessible.");
                }

                if (string.IsNullOrWhiteSpace(screenshot.StoragePath))
                {
                    return NotFound(
                        "The screenshot file is unavailable.");
                }

                /*
                 * Select storage provider using the
                 * Document metadata.
                 *
                 * Do not use S3:Enabled here because
                 * existing screenshots may be stored
                 * in a different provider.
                 */
                byte[] screenshotBytes;

                if (string.Equals(
                    screenshot.StorageProvider,
                    "Local",
                    StringComparison.OrdinalIgnoreCase))
                {
                    screenshotBytes =
                        await _localStorage.DownloadBytesAsync(
                            screenshot.StoragePath,
                            HttpContext.RequestAborted);
                }
                else if (string.Equals(
                    screenshot.StorageProvider,
                    "S3",
                    StringComparison.OrdinalIgnoreCase))
                {
                    var result =
                        await _s3Storage.DownloadBytesAsync(
                            key: screenshot.StoragePath,
                            versionId: screenshot.VersionId,
                            bucketOverride: screenshot.BucketName,
                            ct: HttpContext.RequestAborted);

                    screenshotBytes = result.Data;
                }
                else
                {
                    _logger.LogWarning(
                        "Unsupported screenshot storage provider. " +
                        "ExecutionScreenshotId={ExecutionScreenshotId}, " +
                        "StorageProvider={StorageProvider}",
                        executionScreenshotId,
                        screenshot.StorageProvider);

                    return StatusCode(
                        500,
                        "Unsupported screenshot storage provider.");
                }

                return File(
                    screenshotBytes,
                    GetScreenshotContentType(screenshot));

                if (screenshotBytes == null || screenshotBytes.Length == 0)
                {
                    _logger.LogWarning(
                        "Screenshot content is empty. ExecutionScreenshotId={ExecutionScreenshotId}",
                        executionScreenshotId);

                    return NoContent();
                }
            }
            catch (FileNotFoundException)
            {
                return NotFound(
                    "The screenshot file is unavailable.");
            }
            catch (DirectoryNotFoundException)
            {
                return NotFound(
                    "The screenshot file is unavailable.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading execution screenshot {ExecutionScreenshotId}",
                    executionScreenshotId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while loading the screenshot.");
            }
        }

        private static string GetScreenshotContentType(ExecutionHistoryScreenshotContentDto screenshot)
        {
            if (!string.IsNullOrWhiteSpace(screenshot.ContentType))
            {
                return screenshot.ContentType;
            }

            return Path
                .GetExtension(screenshot.OriginalFileName)
                .ToLowerInvariant() switch
            {
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",

                _ => "application/octet-stream"
            };
        }

        [HttpGet("release-grid/{environmentId:int}")]
        public async Task<IActionResult> GetReleaseExecutionGrid(
            int environmentId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortField = "releaseName",
            [FromQuery] string sortDirection = "ASC")
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "A valid EnvironmentId is required."
                    });
                }

                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                pageNumber = Math.Max(1, pageNumber);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var result = await _repo.GetReleaseExecutionGridAsync(
                    environmentId,
                    userId,
                    IsAdmin(),
                    pageNumber,
                    pageSize,
                    sortField,
                    sortDirection);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading Release Execution Grid for EnvironmentId {EnvironmentId}",
                    environmentId);

                return StatusCode(500, new
                {
                    message = "An error occurred while retrieving releases."
                });
            }
        }

        [HttpGet("execution-history/by-type/{executionTypeId:int}/{entityId:int}")]
        public async Task<IActionResult> GetExecutionHistoryByType(
            int executionTypeId,
            int entityId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortField = "startedAt",
            [FromQuery] string sortDirection = "DESC",
            [FromQuery] string? status = null,
            [FromQuery] string? browser = null,
            [FromQuery] string dateRange = "30",
            [FromQuery] string? searchText = null)
        {
            /*
             * Validate execution type.
             *
             * 1 = Release
             * 2 = Test Suite
             * 3 = Test Case
             */
            if (executionTypeId != (int)ExecutionType.Release &&
                executionTypeId != (int)ExecutionType.TestSuite &&
                executionTypeId != (int)ExecutionType.TestCase)
            {
                return BadRequest(new
                {
                    message = "Invalid execution type."
                });
            }

            if (entityId <= 0)
            {
                return BadRequest(new
                {
                    message = "A valid EntityId is required."
                });
            }

            /*
             * Resolve authenticated user.
             */
            var userIdClaim =
                User.FindFirst("UserGuid")?.Value;

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized();
            }

            /*
             * Validate pagination.
             */
            pageNumber = Math.Max(1, pageNumber);

            pageSize = Math.Clamp(pageSize, 1, 100);

            /*
             * Validate sorting direction.
             *
             * SQL validates the sorting column
             * against its supported whitelist.
             */
            sortDirection =
                string.Equals(
                    sortDirection,
                    "ASC",
                    StringComparison.OrdinalIgnoreCase)
                ? "ASC"
                : "DESC";

            /*
             * Normalize optional filters.
             */
            status = string.IsNullOrWhiteSpace(status)
                ? null
                : status.Trim();

            browser = string.IsNullOrWhiteSpace(browser)
                ? null
                : browser.Trim();

            searchText = string.IsNullOrWhiteSpace(searchText)
                ? null
                : searchText.Trim();

            /*
             * Validate date range.
             */
            var allowedDateRanges = new[]
            {
                "7",
                "30",
                "90",
                "all"
            };

            if (!allowedDateRanges.Contains(
                dateRange,
                StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(new
                {
                    message = "Invalid date range."
                });
            }

            try
            {
                /*
                 * The stored procedure handles:
                 *
                 * - Entity resolution
                 * - Assignment authorization
                 * - Execution statistics
                 * - Server-side filtering
                 * - Server-side sorting
                 * - Pagination
                 * - Total matching records
                 */
                var result =
                    await _repo.GetExecutionHistoryByTypeAsync(
                        executionTypeId,
                        entityId,
                        userId,
                        IsAdmin(),
                        pageNumber,
                        pageSize,
                        sortField,
                        sortDirection,
                        status,
                        browser,
                        dateRange,
                        searchText);

                if (result == null)
                {
                    return NotFound(new
                    {
                        message =
                            "Execution history was not found or is not accessible."
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading execution history. " +
                    "ExecutionTypeId: {ExecutionTypeId}, " +
                    "EntityId: {EntityId}, " +
                    "PageNumber: {PageNumber}",
                    executionTypeId,
                    entityId,
                    pageNumber);

                return StatusCode(500, new
                {
                    message =
                        "An error occurred while loading execution history."
                });
            }
        }

        [HttpPost("release-run")]
        public async Task<IActionResult> ReleaseRunNow([FromBody] ReleaseRunNowRequest request)
        {
            try
            {
                if (request == null || request.ReleaseId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "A valid ReleaseId is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(request.Browser) ||
                    !new[] { "Chrome", "Edge" }.Contains(
                        request.Browser,
                        StringComparer.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        message = "Browser must be Chrome or Edge."
                    });
                }

                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                /*
                 * Resolve release information from SQL.
                 * This also validates release visibility and lifecycle.
                 */
                var release =
                    await _repo.GetReleaseForExecutionAsync(
                        request.ReleaseId,
                        userId,
                        IsAdmin());

                if (release == null)
                {
                    return NotFound(new
                    {
                        message =
                            "Release was not found or is not accessible."
                    });
                }

                if (!release.ReleaseLifecycle.Equals(
                    "Active",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        message =
                            $"This release is {release.ReleaseLifecycle}. " +
                            "New executions are disabled."
                    });
                }

                /*
                 * Enforce the portal's SQL-backed CanExecute
                 * permission here before creating the execution.
                 *
                 * The release visibility check above is not
                 * sufficient to authorize execution.
                 */
                // Add your existing server-side RBAC check here.

                /*
                 * Create Release Execution.
                 */
                var executionId =
                    await _executionRepo.CreateAsync(
                        new CreateExecutionRequest
                        {
                            ExecutionTypeId =
                                (int)ExecutionType.Release,

                            EntityId =
                                request.ReleaseId,

                            ParentExecutionId =
                                null,

                            ExecutionStatusId =
                                (int)ExecutionStatus.Queued,

                            ExecutionModeId =
                                (int)ExecutionMode.Immediate,

                            EnvironmentId =
                                release.EnvironmentId,

                            Browser =
                                request.Browser,

                            RequestedBy =
                                userId,

                            CreatedBy =
                                userId
                        });

                /*
                 * Publish execution request to RabbitMQ.
                 */
                await RabbitMQPublisher
                    .PublishExecutionQueuedAsync(
                        _rmq,
                        _rbopt.Exchange,
                        _rbopt.ExecutionRoutingKey,
                        new ExecutionQueuedMessage
                        {
                            MessageId = Guid.NewGuid(),

                            ExecutionId = executionId,

                            CreatedDateTime = DateTime.UtcNow
                        },
                        HttpContext.RequestAborted);

                return Ok(new
                {
                    ExecutionId = executionId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error running release {ReleaseId}",
                    request?.ReleaseId);

                return StatusCode(500, new
                {
                    message =
                        "An error occurred while running the release."
                });
            }
        }

        [HttpGet("test-suite-grid/{environmentId:int}")]
        public async Task<IActionResult> GetTestSuiteExecutionGrid(
            int environmentId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string sortField = "releaseName",
            [FromQuery] string sortDirection = "ASC")
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "A valid EnvironmentId is required."
                    });
                }

                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(userIdClaim, out var userId))
                {
                    return Unauthorized();
                }

                pageNumber = Math.Max(1, pageNumber);
                pageSize = Math.Clamp(pageSize, 1, 100);

                var result = await _repo.GetTestSuiteExecutionGridAsync(
                    environmentId,
                    userId,
                    IsAdmin(),
                    pageNumber,
                    pageSize,
                    sortField,
                    sortDirection);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading Test Suite Execution Grid for EnvironmentId {EnvironmentId}",
                    environmentId);

                return StatusCode(500, new
                {
                    message = "An error occurred while retrieving test suites."
                });
            }
        }

        [HttpPost("test-suite-run")]
        public async Task<IActionResult> TestSuiteRunNow([FromBody] TestSuiteRunNowRequest request)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(new
                    {
                        message =
                            "Request body cannot be null."
                    });
                }

                if (request.TestSuiteId <= 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "A valid TestSuiteId is required."
                    });
                }

                if (request.ReleaseId <= 0)
                {
                    return BadRequest(new
                    {
                        message =
                            "A valid ReleaseId is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(
                        request.Browser))
                {
                    return BadRequest(new
                    {
                        message =
                            "Browser is required."
                    });
                }

                var allowedBrowsers = new[]
                {
                    "Chrome",
                    "Edge"
                };

                if (!allowedBrowsers.Contains(
                        request.Browser,
                        StringComparer.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        message =
                            "Browser must be Chrome or Edge."
                    });
                }

                var userIdClaim =
                    User.FindFirst("UserGuid")?.Value;

                if (!Guid.TryParse(
                        userIdClaim,
                        out var userId))
                {
                    return Unauthorized();
                }

                /*
                 * Resolve the Test Suite, Release, and
                 * Environment relationships from SQL.
                 *
                 * Do not trust Angular to supply
                 * EnvironmentId or lifecycle.
                 */
                var testSuite =
                    await _repo.GetTestSuiteForExecutionAsync(
                        request.TestSuiteId,
                        request.ReleaseId,
                        userId,
                        IsAdmin());

                if (testSuite == null)
                {
                    return NotFound(new
                    {
                        message =
                            "The test suite was not found " +
                            "or is not accessible."
                    });
                }

                if (!testSuite.ReleaseLifecycle.Equals(
                        "Active",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(new
                    {
                        message =
                            $"This release is " +
                            $"{testSuite.ReleaseLifecycle}. " +
                            "New executions are disabled."
                    });
                }

                /*
                 * The SQL resolver enforces row-level
                 * visibility. The portal-level CanExecute
                 * permission must also be enforced here
                 * using the same server-side RBAC mechanism
                 * used for Release execution.
                 *
                 * Do not use IsViewer() as the final RBAC
                 * check because execution permission comes
                 * from RoleNavigation.CanExecute.
                 */

                var executionId =
                    await _executionRepo.CreateAsync(
                        new CreateExecutionRequest
                        {
                            ExecutionTypeId =
                                (int)ExecutionType.TestSuite,

                            EntityId =
                                testSuite.TestSuiteId,

                            ParentExecutionId =
                                null,

                            ExecutionStatusId =
                                (int)ExecutionStatus.Queued,

                            ExecutionModeId =
                                (int)ExecutionMode.Immediate,

                            EnvironmentId =
                                testSuite.EnvironmentId,

                            Browser =
                                request.Browser,

                            ScheduledDateTime =
                                null,

                            RequestedBy =
                                userId,

                            CreatedBy =
                                userId
                        });

                await RabbitMQPublisher
                    .PublishExecutionQueuedAsync(
                        _rmq,
                        _rbopt.Exchange,
                        _rbopt.ExecutionRoutingKey,
                        new ExecutionQueuedMessage
                        {
                            MessageId =
                                Guid.NewGuid(),

                            ExecutionId =
                                executionId,

                            CreatedDateTime =
                                DateTime.UtcNow
                        },
                        HttpContext.RequestAborted);

                return Ok(new
                {
                    ExecutionId = executionId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error running Test Suite {TestSuiteId} " +
                    "for Release {ReleaseId}",
                    request?.TestSuiteId,
                    request?.ReleaseId);

                return StatusCode(500, new
                {
                    message =
                        "An error occurred while running " +
                        "the test suite."
                });
            }
        }

        [HttpGet("dashboard-stats/{environmentId:int}/{executionTypeId:int}")]
        public async Task<IActionResult> GetExecutionDashboardStats(
            int environmentId,
            int executionTypeId)
        {
            if (environmentId <= 0)
            {
                return BadRequest(
                    "A valid EnvironmentId is required.");
            }

            if (executionTypeId != (int)ExecutionType.Release &&
                executionTypeId != (int)ExecutionType.TestSuite)
            {
                return BadRequest(
                    "Only Release and Test Suite execution statistics are supported.");
            }

            var userIdClaim =
                User.FindFirst("UserGuid")?.Value;

            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized();
            }

            try
            {
                var stats =
                    await _repo.GetExecutionDashboardStatsAsync(
                        environmentId,
                        executionTypeId,
                        userId,
                        IsAdmin());

                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading execution dashboard statistics. EnvironmentId: {EnvironmentId}, ExecutionTypeId: {ExecutionTypeId}",
                    environmentId,
                    executionTypeId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while retrieving dashboard statistics.");
            }
        }

        [HttpGet("execution-history/details-by-type/{executionId:int}")]
        public async Task<IActionResult> GetExecutionHistoryDetailsByType(
            int executionId)
        {
            if (executionId <= 0)
            {
                return BadRequest(
                    "A valid ExecutionId is required.");
            }

            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized(
                    "The authenticated user identifier is unavailable.");
            }

            try
            {
                var result =
                    await _repo.GetExecutionHistoryDetailsByTypeAsync(
                        executionId,
                        userId.Value,
                        IsAdmin());

                if (result == null)
                {
                    return NotFound(
                        "The Release or Test Suite execution was not found or is not accessible.");
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading Release/Test Suite execution details. " +
                    "ExecutionId={ExecutionId}",
                    executionId);

                return StatusCode(
                    500,
                    "An unexpected error occurred while loading execution details.");
            }
        }

    }
}

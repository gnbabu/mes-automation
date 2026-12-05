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
    public class TestCaseExecutionQueueController : ControllerBase
    {
        private readonly ITestCaseExecutionQueueRepository _repo;
        private readonly ITestCaseAssignmentRepository _assignmentRepo;
        private readonly ILogger<TestCaseExecutionQueueController> _logger;
        private readonly IRabbitMqClient _rmq;
        private readonly RabbitMqOptions _rbopt;
        private readonly IExecutionRepository _executionRepo;
        
        private readonly IS3Storage _s3Storage;


        public TestCaseExecutionQueueController(
            ITestCaseExecutionQueueRepository repo,
            ITestCaseAssignmentRepository assignmentRepo,
            IExecutionRepository executionRepo,
            ILogger<TestCaseExecutionQueueController> logger,
            IOptions<RabbitMqOptions> rbopt,
            IRabbitMqClient rmq,
            IS3Storage s3Storage)
        {
            _repo = repo;
            _assignmentRepo = assignmentRepo;
            _executionRepo = executionRepo;
            _logger = logger;
            _rmq = rmq;
            _rbopt = rbopt.Value;
            _s3Storage = s3Storage;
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
                                (int)ExecutionStatus.Pending,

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
                        _rbopt.AutomationRoutingKey,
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
                                    (int)ExecutionStatus.Pending,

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
                            _rbopt.AutomationRoutingKey,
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
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized();

                var releases = await _repo.GetAssignedReleasesForUserAsync(new Guid(userIdClaim));

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error getting releases for current user.");

                return StatusCode(500,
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
            int releaseId)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized();

                var results = await _repo.GetReleaseTestCasesAsync(
                    releaseId,
                    new Guid(userIdClaim));

                return Ok(results);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error retrieving test cases for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    500,
                    "An unexpected error occurred.");
            }
        }

        [HttpGet("my-environments")]
        public async Task<IActionResult> GetMyEnvironments()
        {
            try
            {
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized();

                var environments =
                    await _repo.GetMyEnvironmentsAsync(new Guid(userIdClaim));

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
                var userIdClaim = User.FindFirst("UserGuid")?.Value;

                if (string.IsNullOrWhiteSpace(userIdClaim))
                    return Unauthorized();

                var releases =
                    await _repo.GetReleasesByEnvironmentAsync(
                        environmentId,
                        new Guid(userIdClaim));

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading releases");

                return StatusCode(
                    500,
                    "An unexpected error occurred.");
            }
        }

        [HttpGet("execution-history/{testCaseAssignmentId:int}")]
        public async Task<IActionResult> GetExecutionHistoryPage(
    int testCaseAssignmentId
)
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

        [HttpGet("execution-history/details/{executionId:int}")]
        public async Task<IActionResult> GetExecutionHistoryDetails(
            int executionId
        )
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

        [HttpGet(
    "execution-history/screenshots/{executionScreenshotId:int}"
)]
        public async Task<IActionResult>
    GetExecutionHistoryScreenshot(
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

                var screenshot =
                    await _repo
                        .GetExecutionHistoryScreenshotContentAsync(
                            executionScreenshotId,
                            userId.Value,
                            canViewAll);

                if (screenshot == null)
                {
                    return NotFound(
                        "The screenshot was not found or is not accessible.");
                }

                if (string.IsNullOrWhiteSpace(
                    screenshot.StoragePath))
                {
                    return NotFound(
                        "The screenshot file is unavailable.");
                }

                var result =
                    await _s3Storage.DownloadBytesAsync(
                        key: screenshot.StoragePath,
                        versionId: screenshot.VersionId,
                        bucketOverride: screenshot.BucketName,
                        ct: HttpContext.RequestAborted);

                return File(
                    result.Data,
                    GetScreenshotContentType(screenshot));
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


    }
}

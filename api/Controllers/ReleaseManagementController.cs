using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Mail;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReleaseManagementController : ControllerBase
    {
        private readonly IReleaseManagementRepository _repo;
        private readonly ILogger<ReleaseManagementController> _logger;

        public ReleaseManagementController(
            IReleaseManagementRepository repo,
            ILogger<ReleaseManagementController> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        //
        // RELEASE TEST SUITES
        //

        [HttpGet("releases/{releaseId:int}/test-suites")]
        public async Task<IActionResult> GetTestSuites(
            int releaseId)
        {
            try
            {
                var testSuites =
                    await _repo.GetReleaseTestSuitesAsync(
                        releaseId);

                return Ok(testSuites);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test suites for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading release test suites.");
            }
        }

        [HttpPost("releases/{releaseId:int}/test-suites")]
        public async Task<IActionResult> AddTestSuite(
            int releaseId,
            [FromBody] ReleaseTestSuiteRequest request)
        {
            try
            {
                await _repo.AddTestSuiteAsync(
                    releaseId,
                    request.TestSuiteId,
                    request.AddedBy);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error adding TestSuite {TestSuiteId} to Release {ReleaseId}",
                    request.TestSuiteId,
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while adding the test suite.");
            }
        }

        [HttpDelete("releases/{releaseId:int}/test-suites/{testSuiteId:int}")]
        public async Task<IActionResult> RemoveTestSuite(
            int releaseId,
            int testSuiteId)
        {
            try
            {
                await _repo.RemoveTestSuiteAsync(
                    releaseId,
                    testSuiteId);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error removing TestSuite {TestSuiteId} from Release {ReleaseId}",
                    testSuiteId,
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while removing the test suite.");
            }
        }

        [HttpPut("releases/{releaseId:int}/status")]
        public async Task<IActionResult>
            ToggleStatus(int releaseId, [FromBody] ReleaseStatusRequest request)
        {
            try
            {
                await _repo.ToggleStatusAsync(
                    releaseId,
                    request.IsActive,
                    request.ModifiedBy);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error toggling status for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    "An error occurred while updating the release status.");
            }
        }

        [HttpDelete("releases/{releaseId:int}")]
        public async Task<IActionResult> DeleteRelease(int releaseId,
            [FromQuery] Guid modifiedBy)
        {
            try
            {
                await _repo.DeleteReleaseAsync(
                    releaseId,
                    modifiedBy);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error deleting ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    "An error occurred while deleting the release.");
            }
        }

        //
        // RELEASE TEST CASES
        //

        [HttpGet("releases/{releaseId:int}/test-cases")]
        public async Task<IActionResult> GetTestCases(
            int releaseId)
        {
            try
            {
                var testCases =
                    await _repo.GetReleaseTestCasesAsync(
                        releaseId);

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test cases for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading release test cases.");
            }
        }

        [HttpPost("releases/{releaseId:int}/test-cases")]
        public async Task<IActionResult> AddTestCase(
            int releaseId,
            [FromBody] ReleaseTestCaseRequest request)
        {
            try
            {
                await _repo.AddTestCaseAsync(
                    releaseId,
                    request.TestCaseId,
                    request.AddedBy);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error adding TestCase {TestCaseId} to Release {ReleaseId}",
                    request.TestCaseId,
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while adding the test case.");
            }
        }

        [HttpDelete("releases/{releaseId:int}/test-cases/{testCaseId}")]
        public async Task<IActionResult> RemoveTestCase(
            int releaseId,
            int testCaseId)
        {
            try
            {
                await _repo.RemoveTestCaseAsync(
                    releaseId,
                    testCaseId);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error removing TestCase {TestCaseId} from Release {ReleaseId}",
                    testCaseId,
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while removing the test case.");
            }
        }

        //
        // BULK OPERATIONS
        //

        [HttpPost("releases/{releaseId:int}/bulk-test-suites")]
        public async Task<IActionResult> AddTestSuites(
            int releaseId,
            [FromBody] ReleaseBulkTestSuiteRequest request)
        {
            try
            {
                await _repo.AddTestSuitesAsync(
                    releaseId,
                    request.TestSuiteIds,
                    request.AddedBy);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error adding test suites to Release {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while adding test suites.");
            }
        }

        [HttpPost("releases/{releaseId:int}/bulk-test-cases")]
        public async Task<IActionResult> AddTestCases(
            int releaseId,
            [FromBody] ReleaseBulkTestCaseRequest request)
        {
            try
            {
                await _repo.AddTestCasesAsync(
                    releaseId,
                    request.TestCaseIds,
                    request.AddedBy);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error adding test cases to Release {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while adding test cases.");
            }
        }

        //
        // RELEASE SUMMARY
        //

        [HttpGet("releases/{releaseId:int}/summary")]
        public async Task<IActionResult> GetSummary(
            int releaseId)
        {
            try
            {
                var summary = new
                {
                    TestSuiteCount =
                        await _repo.GetTestSuiteCountAsync(
                            releaseId),

                    TestCaseCount =
                        await _repo.GetTestCaseCountAsync(
                            releaseId),

                    EstimatedDurationSeconds =
                        await _repo.GetEstimatedDurationSecondsAsync(
                            releaseId)
                };

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading release summary for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading release summary.");
            }
        }

        //
        // RELEASES
        //

        [HttpGet("releases")]
        public async Task<IActionResult> GetReleases()
        {
            try
            {
                var releases =
                    await _repo.GetReleasesAsync();

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading releases.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading releases.");
            }
        }

        [HttpGet("releases/{releaseId:int}")]
        public async Task<IActionResult> GetRelease(
            int releaseId)
        {
            try
            {
                var release =
                    await _repo.GetReleaseByIdAsync(
                        releaseId);

                if (release == null)
                {
                    return NotFound(
                        $"Release {releaseId} was not found.");
                }

                return Ok(release);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading the release.");
            }
        }

        [HttpPost("releases")]
        public async Task<IActionResult> CreateRelease(
            [FromBody] ReleaseRequest request)
        {
            try
            {
                var workflowError = ValidateWorkflow(request.Workflow);

                if (workflowError != null)
                {
                    return BadRequest(workflowError);
                }

                var releaseId =
                    await _repo.CreateReleaseAsync(
                        request);

                return Ok(new
                {
                    ReleaseId = releaseId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error creating release {ReleaseName}",
                    request.ReleaseName);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while creating the release.");
            }
        }

        [HttpPut("releases/{releaseId:int}")]
        public async Task<IActionResult> UpdateRelease(
            int releaseId,
            [FromBody] ReleaseRequest request)
        {
            try
            {
                var workflowError = ValidateWorkflow(request.Workflow);

                if (workflowError != null)
                {
                    return BadRequest(workflowError);
                }

                if (request.Workflow != null)
                {
                    var existingRelease =
                        await _repo.GetReleaseByIdAsync(releaseId);

                    if (existingRelease == null)
                    {
                        return NotFound(
                            $"Release {releaseId} was not found.");
                    }

                    if (!string.Equals(
                        existingRelease.ReleaseLifecycle,
                        "Draft",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        return Conflict(
                            "Workflow configuration can only be modified while the release is in Draft.");
                    }
                }

                await _repo.UpdateReleaseAsync(
                    releaseId,
                    request);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while updating the release.");
            }
        }

        //
        // ENVIRONMENTS
        //

        [HttpGet("environments")]
        public async Task<IActionResult> GetEnvironments()
        {
            try
            {
                var environments =
                    await _repo.GetEnvironmentsAsync();

                return Ok(environments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading environments for Release Management.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading environments.");
            }
        }

        //
        // AVAILABLE TEST SUITES
        //

        [HttpGet("test-suites")]
        public async Task<IActionResult>
            GetAvailableTestSuites()
        {
            try
            {
                var testSuites =
                    await _repo.GetTestSuitesAsync();

                return Ok(testSuites);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading available test suites.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading test suites.");
            }
        }

        //
        // AVAILABLE TEST CASES
        //

        [HttpGet("test-cases")]
        public async Task<IActionResult>
            GetAvailableTestCases()
        {
            try
            {
                var testCases =
                    await _repo.GetTestCasesAsync();

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading available test cases.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading test cases.");
            }
        }

        [HttpGet(
            "test-suites/{testSuiteId:int}/test-cases")]
        public async Task<IActionResult>
            GetTestCasesByTestSuite(
                int testSuiteId)
        {
            try
            {
                var testCases =
                    await _repo.GetTestCasesByTestSuiteAsync(
                        testSuiteId);

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test cases for TestSuiteId {TestSuiteId}",
                    testSuiteId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading test cases.");
            }
        }

        //
        // TEST CASE TYPES
        //

        [HttpGet("test-case-types")]
        public async Task<IActionResult>
            GetTestCaseTypes()
        {
            try
            {
                var testCaseTypes =
                    await _repo.GetTestCaseTypesAsync();

                return Ok(testCaseTypes);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test case types.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading test case types.");
            }
        }

        [HttpPut("releases/{releaseId:int}/activate")]
        public async Task<IActionResult> ActivateRelease(int releaseId, [FromBody] ReleaseActivationRequest request)        
        {
            try
            {
                if (request.ActivatedBy == Guid.Empty)
                {
                    return BadRequest(
                        "ActivatedBy is required.");
                }

                var release =
                    await _repo.GetReleaseByIdAsync(
                        releaseId);

                if (release == null)
                {
                    return NotFound(
                        $"Release {releaseId} was not found.");
                }

                if (release.IsDeleted)
                {
                    return BadRequest(
                        "A deleted release cannot be activated.");
                }

                if (string.Equals(
                    release.ReleaseLifecycle,
                    "Active",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return Conflict(
                        "The release has already been activated.");
                }

                await _repo.ActivateReleaseAsync(
                    releaseId,
                    request.ActivatedBy);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error activating ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while activating the release.");
            }
        }

        private static string? ValidateWorkflow(ReleaseWorkflowDto? workflow)
        {
            if (workflow == null || !workflow.IsEnabled)
                return null;

            if (workflow.Steps == null || workflow.Steps.Count == 0)
                return "At least one workflow step is required.";

            var assignedTestCases = new HashSet<int>();

            for (int i = 0; i < workflow.Steps.Count; i++)
            {
                var step = workflow.Steps[i];

                if (string.IsNullOrWhiteSpace(step.StepName))
                    return $"Step {i + 1} requires a name.";

                if (step.StepOrder != i + 1)
                    return "Workflow steps must have consecutive ordering.";

                if (step.StepType != "TestCase" &&
                    step.StepType != "TestCaseGroup")
                    return $"Invalid step type in step {i + 1}.";

                if (step.ExecutionMode != "Sequential" &&
                    step.ExecutionMode != "Parallel")
                    return $"Invalid execution mode in step {i + 1}.";

                if (step.FailureBehavior != "Continue" &&
                    step.FailureBehavior != "Stop")
                    return $"Invalid failure behavior in step {i + 1}.";

                if (step.TestCaseIds == null)
                    return $"Step {i + 1} requires test cases.";

                if (step.StepType == "TestCase" &&
                    step.TestCaseIds.Count != 1)
                    return $"Step {i + 1} must contain exactly one test case.";

                if (step.StepType == "TestCaseGroup" &&
                    step.TestCaseIds.Count < 2)
                    return $"Step {i + 1} must contain at least two test cases.";

                foreach (var testCaseId in step.TestCaseIds)
                {
                    if (testCaseId <= 0)
                        return $"Step {i + 1} contains an invalid test case.";

                    if (!assignedTestCases.Add(testCaseId))
                        return $"Test Case {testCaseId} appears in multiple steps.";
                }
            }

            var notification = workflow.Notification;

            if (notification?.IsEnabled == true)
            {
                if (notification.RecipientEmails == null ||
                    notification.RecipientEmails.Count == 0)
                {
                    return "At least one notification recipient is required.";
                }

                foreach (var email in notification.RecipientEmails)
                {
                    if (string.IsNullOrWhiteSpace(email) ||
                        email.Length > 255)
                    {
                        return "Invalid notification recipient email address.";
                    }

                    try
                    {
                        var address = new MailAddress(email);

                        if (!string.Equals(
                            address.Address,
                            email,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            return $"Invalid notification recipient: {email}";
                        }
                    }
                    catch (FormatException)
                    {
                        return $"Invalid notification recipient: {email}";
                    }
                }

                if (!notification.IncludeTestResults &&
                    !notification.IncludeExecutionLogs)
                {
                    return "Select at least one report content option.";
                }
            }

            return null;
        }
    }
}
using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TestCaseAssignmentsController : ControllerBase
    {
        private readonly ITestCaseAssignmentRepository _repository;
        private readonly ILogger<TestCaseAssignmentsController> _logger;


        public TestCaseAssignmentsController(ITestCaseAssignmentRepository repository,
                                            ILogger<TestCaseAssignmentsController> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        [HttpGet("{assignedUserId:guid}/{assignmentName}")]
        public async Task<IActionResult>
            GetTestCasesByAssignmentAndUserAsync(
                Guid assignedUserId,
                string assignmentName)
        {
            try
            {
                if (assignedUserId == Guid.Empty)
                {
                    return BadRequest(
                        "AssignedUserId is required.");
                }

                if (string.IsNullOrWhiteSpace(
                    assignmentName))
                {
                    return BadRequest(
                        "AssignmentName is required.");
                }

                var testCases =
                    await _repository
                        .GetTestCasesByAssignmentNameAndUserAsync(
                            assignmentName,
                            assignedUserId);

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error fetching Test Cases for AssignedUserId {AssignedUserId} and AssignmentName {AssignmentName}",
                    assignedUserId,
                    assignmentName);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading assigned Test Cases.");
            }
        }

        [HttpPost("create-or-update")]
        public async Task<IActionResult>
            CreateOrUpdateAssignmentWithTestCasesAsync(
                [FromBody] AssignmentCreateUpdateRequest request)
        {
            try
            {
                if (request == null)
                {
                    return BadRequest(
                        "Invalid request: Assignment is missing.");
                }

                request.TestCases ??=
                    Enumerable.Empty<TestCaseRequestModel>();

                if (request.ReleaseId <= 0)
                {
                    return BadRequest(
                        "ReleaseId is required.");
                }

                if (request.AssignedUser == Guid.Empty)
                {
                    return BadRequest(
                        "AssignedUser is required.");
                }

                if (request.AssignedBy == Guid.Empty)
                {
                    return BadRequest(
                        "AssignedBy is required.");
                }

                var assignmentBehavior =
                    request.AssignmentBehavior?
                        .Trim()
                        .ToLowerInvariant();

                if (
                    assignmentBehavior != "add" &&
                    assignmentBehavior != "replace"
                )
                {
                    return BadRequest(
                        "AssignmentBehavior must be either 'add' or 'replace'.");
                }

                request.AssignmentBehavior =
                    assignmentBehavior;

                var lockedCount =
                    await _repository
                        .CreateOrUpdateAssignmentWithTestCasesAsync(
                            request);

                var message =
                    lockedCount > 0
                        ? $"Assignment and test cases synced successfully. {lockedCount} test case(s) could not be changed because they have already been executed."
                        : "Assignment and test cases synced successfully.";

                return Ok(new
                {
                    Message = message,
                    LockedCount = lockedCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while syncing assignment with test cases");

                return StatusCode(
                    500,
                    $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("release-assigned-testcases")]
        public async Task<IActionResult> GetAllAssignedTestCasesForReleaseAsync(int releaseId)
        {
            try
            {
                if (releaseId <= 0)
                    return BadRequest("ReleaseId is required.");

                var testCases = await _repository.GetAllAssignedTestCasesForReleaseAsync(releaseId);

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while fetching assigned test cases for release");
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        [HttpGet("assigned-to/{userId:guid}")]
        public async Task<IActionResult>
            GetAssignmentsByUserIdAsync(
                Guid userId)
        {
            try
            {
                if (userId == Guid.Empty)
                {
                    return BadRequest(
                        "UserId is required.");
                }

                var assignments =
                    await _repository
                        .GetAssignmentsByUserIdAsync(
                            userId);

                return Ok(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error fetching assignments for UserId {UserId}",
                    userId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading assignments.");
            }
        }

        [HttpGet("environments")]
        public async Task<IActionResult> GetEnvironmentsAsync()
        {
            try
            {
                var environments =
                    await _repository.GetEnvironmentsAsync();

                return Ok(environments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while fetching environments");

                return StatusCode(
                    500,
                    $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("releases-by-environment/{environmentId:int}")]
        public async Task<IActionResult> GetReleasesByEnvironmentAsync(
            int environmentId)
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest("EnvironmentId is required.");
                }

                var releases =
                    await _repository
                        .GetReleasesByEnvironmentAsync(
                            environmentId);

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while fetching releases by environment");

                return StatusCode(
                    500,
                    $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("test-suites-by-release/{releaseId:int}")]
        public async Task<IActionResult> GetTestSuitesByReleaseAsync(
            int releaseId)
        {
            try
            {
                if (releaseId <= 0)
                {
                    return BadRequest("ReleaseId is required.");
                }

                var testSuites =
                    await _repository
                        .GetTestSuitesByReleaseAsync(
                            releaseId);

                return Ok(testSuites);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while fetching test suites");

                return StatusCode(
                    500,
                    $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("test-cases-by-testsuite/{testSuiteId:int}")]
        public async Task<IActionResult> GetTestCasesByTestSuiteAsync(
            int testSuiteId)
        {
            try
            {
                if (testSuiteId <= 0)
                {
                    return BadRequest("TestSuiteId is required.");
                }

                var testCases =
                    await _repository
                        .GetTestCasesByTestSuiteAsync(
                            testSuiteId);

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while fetching test cases");

                return StatusCode(
                    500,
                    $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("releases/{releaseId:int}/test-suites/{testSuiteId:int}/test-cases")]
        public async Task<IActionResult> GetReleaseTestCasesByTestSuiteAsync(
            int releaseId,
            int testSuiteId)
        {
            try
            {
                if (releaseId <= 0 || testSuiteId <= 0)
                {
                    return BadRequest(
                        "Valid ReleaseId and TestSuiteId are required.");
                }

                var testCases =
                    await _repository.GetReleaseTestCasesByTestSuiteAsync(
                        releaseId,
                        testSuiteId);

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test cases for ReleaseId {ReleaseId}, TestSuiteId {TestSuiteId}",
                    releaseId,
                    testSuiteId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Unable to load release test cases.");
            }
        }

        [HttpGet("release/{releaseId:int}")]
        public async Task<IActionResult>
            GetAssignmentsByReleaseAsync(
                int releaseId,
                [FromQuery] bool includeInactive = false)
        {
            try
            {
                if (releaseId <= 0)
                {
                    return BadRequest(
                        "ReleaseId is required.");
                }

                var results =
                    await _repository
                        .GetAssignmentsByReleaseAsync(
                            releaseId,
                            includeInactive);

                return Ok(results);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading assignments for ReleaseId {ReleaseId}",
                    releaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading assignments.");
            }
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsersAsync()
        {
            try
            {
                var users =
                    await _repository.GetUsersAsync();

                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while fetching users for Test Case Assignment");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading users.");
            }
        }

        [HttpPut("{testCaseAssignmentId:int}/unassign")] public async Task<IActionResult> 
            UnassignTestCaseAsync(int testCaseAssignmentId, [FromBody] UnassignTestCaseRequest request)
        {
            try
            {
                if (testCaseAssignmentId <= 0)
                {
                    return BadRequest(
                        "TestCaseAssignmentId is required.");
                }

                if (request == null)
                {
                    return BadRequest(
                        "Invalid request.");
                }

                if (request.ModifiedBy == Guid.Empty)
                {
                    return BadRequest(
                        "ModifiedBy is required.");
                }

                var result =
                    await _repository
                        .UnassignTestCaseAsync(
                            testCaseAssignmentId,
                            request.ModifiedBy);

                if (result == 0)
                {
                    return NotFound(
                        "The Test Case assignment was not found.");
                }

                if (result == 2)
                {
                    return Conflict(
                        new
                        {
                            Message =
                                "The Test Case cannot be unassigned because execution has already started."
                        });
                }

                return Ok(
                    new
                    {
                        Message =
                            "Test Case unassigned successfully."
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error unassigning TestCaseAssignmentId {TestCaseAssignmentId}",
                    testCaseAssignmentId);

                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    "An error occurred while unassigning the Test Case.");
            }
        }

        [HttpGet("history/environment/{environmentId:int}/release/{releaseId:int}")] 
        public async Task<IActionResult> GetAssignmentHistoryByEnvironmentAndRelease(int environmentId, int releaseId)
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest(
                        "A valid Environment ID is required.");
                }

                if (releaseId <= 0)
                {
                    return BadRequest(
                        "A valid Release ID is required.");
                }

                var history =
                    await _repository.GetAssignmentHistoryByEnvironmentAndReleaseAsync(
                            environmentId,
                            releaseId);

                return Ok(history);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error with Test Case Assignment History {environmentId} {releaseId}",
                    environmentId, releaseId);

                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    "An error occurred while unassigning the Test Case.");
            }
        }


        [HttpGet("history/assignment/{testCaseAssignmentId:int}")] 
        public async Task<IActionResult> GetAssignmentHistoryByAssignmentId(int testCaseAssignmentId)
        {
            try
            {
                if (testCaseAssignmentId <= 0)
                {
                    return BadRequest(
                        "A valid Test Case Assignment ID is required.");
                }

                var history =
                    await _repository.GetAssignmentHistoryByAssignmentIdAsync(
                            testCaseAssignmentId);

                return Ok(history);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error with Test Case Assignment History {TestCaseAssignmentId}",
                    testCaseAssignmentId);

                return StatusCode(
                    StatusCodes
                        .Status500InternalServerError,
                    "An error occurred while unassigning the Test Case.");
            }
        }
    }
}


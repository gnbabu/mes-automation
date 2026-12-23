using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TestCaseExecutionLogController : ControllerBase
    {
        private readonly ITestCaseExecutionLogRepository _repo;

        private readonly ILogger<TestCaseExecutionLogController>
            _logger;

        public TestCaseExecutionLogController(
            ITestCaseExecutionLogRepository repo,
            ILogger<TestCaseExecutionLogController> logger)
        {
            _repo =
                repo;

            _logger =
                logger;
        }

        [HttpPost]
        public async Task<IActionResult> Add(
    [FromBody] TestCaseExecutionLog log)
        {
            try
            {
                if (log == null)
                {
                    return BadRequest(
                        "Execution log is required.");
                }

                if (log.ExecutionId <= 0)
                {
                    return BadRequest(
                        "ExecutionId must be valid.");
                }

                if (log.TestCaseAssignmentId <= 0)
                {
                    return BadRequest(
                        "TestCaseAssignmentId must be valid.");
                }

                if (log.ExecutionTestCaseId.HasValue &&
                    log.ExecutionTestCaseId.Value <= 0)
                {
                    return BadRequest(
                        "ExecutionTestCaseId must be greater than zero.");
                }

                if (log.WorkflowLeaseToken.HasValue &&
                    log.WorkflowLeaseToken.Value == Guid.Empty)
                {
                    return BadRequest(
                        "WorkflowLeaseToken is invalid.");
                }

                if (string.IsNullOrWhiteSpace(log.StepName))
                {
                    return BadRequest(
                        "StepName is required.");
                }

                if (string.IsNullOrWhiteSpace(log.LogMessage))
                {
                    return BadRequest(
                        "LogMessage is required.");
                }

                if (log.LogLevel == TestCaseLogLevel.Fail &&
                    log.ExecutionStatus != ExecutionStatus.Failed)
                {
                    return BadRequest(
                        "A Fail log must have ExecutionStatus = Failed.");
                }

                if (log.LogLevel == TestCaseLogLevel.Warning &&
                    log.ExecutionStatus == ExecutionStatus.Failed)
                {
                    return BadRequest(
                        "A Warning log cannot have ExecutionStatus = Failed.");
                }

                /*
                 * Database validation must occur inside AddAsync:
                 *
                 * 1. ExecutionTestCaseId belongs to ExecutionId.
                 * 2. TestCaseAssignmentId matches the detail record.
                 * 3. Workflow execution requires a valid lease.
                 * 4. Lease token must not be persisted.
                 */
                var testCaseExecutionLogId =
                    await _repo.AddAsync(log);

                return Ok(new
                {
                    TestCaseExecutionLogId = testCaseExecutionLogId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to save Test Case execution log. " +
                    "ExecutionId={ExecutionId}, " +
                    "ExecutionTestCaseId={ExecutionTestCaseId}, " +
                    "TestCaseAssignmentId={TestCaseAssignmentId}, " +
                    "StepName={StepName}",
                    log?.ExecutionId,
                    log?.ExecutionTestCaseId,
                    log?.TestCaseAssignmentId,
                    log?.StepName);

                // TEMPORARY: Development diagnostics only.
                if (HttpContext.RequestServices
                    .GetRequiredService<IHostEnvironment>()
                    .IsDevelopment())
                {
                    return StatusCode(500, new
                    {
                        Message = ex.Message,
                        InnerException = ex.InnerException?.Message
                    });
                }

                return StatusCode(
                    500,
                    "Failed to save Test Case execution log.");
            }
        }

        /*
         * GET:
         * api/TestCaseExecutionLog/executions/1276/
         * test-case-assignments/20
         */
        [HttpGet(
            "executions/{executionId:int}/" +
            "test-case-assignments/" +
            "{testCaseAssignmentId:int}")]
        public async Task<IActionResult>
            GetByTestCaseAssignment(
                int executionId,
                int testCaseAssignmentId)
        {
            if (
                executionId <= 0 ||
                testCaseAssignmentId <= 0
            )
            {
                return BadRequest(
                    "ExecutionId and TestCaseAssignmentId " +
                    "must be valid.");
            }

            var logs =
                await _repo
                    .GetByTestCaseAssignmentAsync(
                        executionId,
                        testCaseAssignmentId);

            return Ok(logs);
        }

        /*
         * GET:
         * api/TestCaseExecutionLog/executions/1276
         */
        [HttpGet("executions/{executionId:int}")]
        public async Task<IActionResult> GetByExecution(
            int executionId)
        {
            if (executionId <= 0)
            {
                return BadRequest(
                    "ExecutionId must be valid.");
            }

            var logs =
                await _repo
                    .GetByExecutionAsync(
                        executionId);

            return Ok(logs);
        }

        /*
         * Optional aggregate view.
         *
         * This returns Test Case logs related to a Release,
         * including logs created by descendant TestSuite and
         * TestCase executions.
         */
        [HttpGet("releases/{releaseId:int}")]
        public async Task<IActionResult> GetByRelease(
            int releaseId)
        {
            if (releaseId <= 0)
            {
                return BadRequest(
                    "ReleaseId must be valid.");
            }

            var logs =
                await _repo
                    .GetByReleaseAsync(
                        releaseId);

            return Ok(logs);
        }
    }
}
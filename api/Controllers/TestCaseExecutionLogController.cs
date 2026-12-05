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

        /*
         * POST:
         * api/TestCaseExecutionLog
         *
         * Called by the isolated TestRunner using the
         * TestRunner service JWT.
         */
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

                if (string.IsNullOrWhiteSpace(
                    log.StepName))
                {
                    return BadRequest(
                        "StepName is required.");
                }

                if (string.IsNullOrWhiteSpace(
                    log.LogMessage))
                {
                    return BadRequest(
                        "LogMessage is required.");
                }

                /*
                 * A failed log must represent a failed
                 * execution state.
                 */
                if (
                    log.LogLevel ==
                        TestCaseLogLevel.Fail
                    &&
                    log.ExecutionStatus !=
                        ExecutionStatus.Failed
                )
                {
                    return BadRequest(
                        "A Fail log must have " +
                        "ExecutionStatus = Failed.");
                }

                /*
                 * Warning logs must not mark the execution
                 * as failed.
                 */
                if (
                    log.LogLevel ==
                        TestCaseLogLevel.Warning
                    &&
                    log.ExecutionStatus ==
                        ExecutionStatus.Failed
                )
                {
                    return BadRequest(
                        "A Warning log cannot have " +
                        "ExecutionStatus = Failed.");
                }

                var testCaseExecutionLogId =
                    await _repo.AddAsync(
                        log);

                return Ok(
                    new
                    {
                        TestCaseExecutionLogId =
                            testCaseExecutionLogId
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to save Test Case execution log. " +
                    "ExecutionId={ExecutionId}, " +
                    "TestCaseAssignmentId=" +
                    "{TestCaseAssignmentId}, " +
                    "StepName={StepName}",
                    log?.ExecutionId,
                    log?.TestCaseAssignmentId,
                    log?.StepName);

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
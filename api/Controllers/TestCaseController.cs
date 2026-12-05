using AutomationAPI.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TestCaseController : ControllerBase
    {
        private readonly ITestCaseRepository _repo;
        private readonly ILogger<TestCaseController> _logger;

        public TestCaseController(
            ITestCaseRepository repo,
            ILogger<TestCaseController> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var testCases =
                    await _repo.GetAllAsync();

                return Ok(testCases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test cases.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading test cases.");
            }
        }

        [HttpGet("{testCaseId}")]
        public async Task<IActionResult> GetById(
            string testCaseId)
        {
            try
            {
                var testCase =
                    await _repo.GetByIdAsync(
                        testCaseId);

                if (testCase == null)
                {
                    return NotFound();
                }

                return Ok(testCase);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error loading test case {TestCaseId}",
                    testCaseId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while loading the test case.");
            }
        }

        [HttpGet("test-suite/{testSuiteId:int}")]
        public async Task<IActionResult> GetByTestSuite(
            int testSuiteId)
        {
            try
            {
                var testCases =
                    await _repo.GetByTestSuiteAsync(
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
                    "An error occurred while loading the test cases.");
            }
        }
    }
}
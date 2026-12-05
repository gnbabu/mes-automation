using AutomationAPI.Repositories.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardRepository
            _repository;

        private readonly ILogger<DashboardController>
            _logger;

        public DashboardController(
            IDashboardRepository repository,
            ILogger<DashboardController> logger)
        {
            _repository = repository;
            _logger = logger;
        }


        [HttpGet("releases")]
        public async Task<IActionResult>
            GetReleasesAsync()
        {
            try
            {
                var result =
                    await _repository
                        .GetReleasesAsync();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard releases.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve dashboard releases.");
            }
        }


        [HttpGet("summary/release/{releaseId:int}/environment/{environmentId:int}")]
        public async Task<IActionResult> GetSummaryAsync(int releaseId, int environmentId)
        {
            try
            {
                var result =
                    await _repository
                        .GetSummaryAsync(
                            releaseId,
                            environmentId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard summary. " +
                    "ReleaseId={ReleaseId}, " +
                    "EnvironmentId={EnvironmentId}",
                    releaseId,
                    environmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve dashboard summary.");
            }
        }

        [HttpGet("execution-overview/release/{releaseId:int}/environment/{environmentId:int}")]
        public async Task<IActionResult>
            GetExecutionOverviewAsync(
                int releaseId,
                int environmentId)
        {
            try
            {
                var result =
                    await _repository
                        .GetExecutionOverviewAsync(
                            releaseId,
                            environmentId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard execution overview. " +
                    "ReleaseId={ReleaseId}, " +
                    "EnvironmentId={EnvironmentId}",
                    releaseId,
                    environmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve execution overview.");
            }
        }


        [HttpGet("execution-trend/release/{releaseId:int}/environment/{environmentId:int}")]
        public async Task<IActionResult> GetExecutionTrendAsync(
            int releaseId,
            int environmentId)
        {
            try
            {
                var result =
                    await _repository
                        .GetExecutionTrendAsync(
                            releaseId,
                            environmentId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard execution trend. " +
                    "ReleaseId={ReleaseId}, " +
                    "EnvironmentId={EnvironmentId}",
                    releaseId,
                    environmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve execution trend.");
            }
        }


        [HttpGet("execution-details/release/{releaseId:int}/environment/{environmentId:int}")]
        public async Task<IActionResult> GetExecutionDetailsAsync(int releaseId, int environmentId)
        {
            try
            {
                var result =
                    await _repository
                        .GetExecutionDetailsAsync(
                            releaseId,
                            environmentId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard execution details. " +
                    "ReleaseId={ReleaseId}, " +
                    "EnvironmentId={EnvironmentId}",
                    releaseId,
                    environmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve execution details.");
            }
        }


        [HttpGet("results/release/{releaseId:int}/environment/{environmentId:int}")]
        public async Task<IActionResult> GetResultsAsync(
            int releaseId,
            int environmentId)
        {
            try
            {
                var result =
                    await _repository
                        .GetResultsAsync(
                            releaseId,
                            environmentId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard results. " +
                    "ReleaseId={ReleaseId}, " +
                    "EnvironmentId={EnvironmentId}",
                    releaseId,
                    environmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve dashboard results.");
            }
        }


        [HttpGet("execution-logs/release/{releaseId}/environment/{environmentId}")]
        public async Task<IActionResult>
            GetExecutionLogsAsync(
                int releaseId,
                int environmentId)
        {
            try
            {
                var result =
                    await _repository
                        .GetExecutionLogsAsync(
                            releaseId,
                            environmentId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard execution logs. " +
                    "ReleaseId={ReleaseId}, EnvironmentId={EnvironmentId}",
                    releaseId,
                    environmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve execution logs.");
            }
        }


        [HttpGet("environments")]
        public async Task<IActionResult>
            GetEnvironmentsAsync()
        {
            try
            {
                var result =
                    await _repository
                        .GetEnvironmentsAsync();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard environments.");

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve dashboard environments.");
            }
        }


        [HttpGet("releases/environment/{environmentId}")]
        public async Task<IActionResult>
            GetReleasesByEnvironmentAsync(
                int environmentId)
        {
            try
            {
                var result =
                    await _repository
                        .GetReleasesByEnvironmentAsync(
                            environmentId);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve dashboard releases " +
                    "for EnvironmentId={EnvironmentId}",
                    environmentId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "Failed to retrieve releases for the environment.");
            }
        }
    }
}
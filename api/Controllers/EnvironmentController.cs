using System.Security.Claims;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class EnvironmentController : ControllerBase
    {
        private readonly IEnvironmentRepository _repo;
        private readonly IActivityLogService _activityLog;
        private readonly ILogger<EnvironmentController> _logger;

        public EnvironmentController(IEnvironmentRepository repo, IActivityLogService activityLog, ILogger<EnvironmentController> logger)
        {
            _repo = repo;
            _activityLog = activityLog;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var environments = await _repo.GetAllAsync();

                return Ok(environments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve environments.");

                return StatusCode(
                    500,
                    "Failed to retrieve environments.");
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid Environment Id");

            try
            {
                var env = await _repo.GetByIdAsync(id);

                return env == null
                    ? NotFound()
                    : Ok(env);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve environment {EnvironmentId}.",
                    id);

                return StatusCode(
                    500,
                    "Failed to retrieve environment.");
            }
        }

        // POST: api/environments
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] EnvironmentRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            int id;
            try
            {
                id = await _repo.CreateAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create environment {EnvironmentName}", request.EnvironmentName);
                return Conflict(GetUserMessage(ex, "An environment with that name already exists."));
            }

            await _activityLog.CreatedAsync(
                "Environment",
                id,
                request.EnvironmentName,
                this.GetAuditUserId(),
                this.GetAuditUserName(),
                new
                {
                    environmentName = request.EnvironmentName,
                    environmentUrl = request.EnvironmentUrl,
                    requiresAuthentication = request.RequiresAuthentication,
                    enableSso = request.EnableSso
                });

            return Ok(new { EnvironmentId = id });
        }

        // PUT: api/environments
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] EnvironmentRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!request.EnvironmentId.HasValue || request.EnvironmentId <= 0)
                return BadRequest("EnvironmentId is required for update");

            var existing = await _repo.GetByIdAsync(request.EnvironmentId.Value);
            if (existing == null)
                return NotFound();

            var currentUserId = GetCurrentUserId();

            if (!currentUserId.HasValue)
            {
                return Unauthorized();
            }

            request.ModifiedBy = currentUserId.Value;

            try
            {
                await _repo.UpdateAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to update environment {EnvironmentId}", request.EnvironmentId);
                return Conflict(GetUserMessage(ex, "An environment with that name already exists."));
            }

            var changes = new List<ActivityFieldChange>();

            if (existing.EnvironmentName != request.EnvironmentName)
            {
                changes.Add(new ActivityFieldChange
                {
                    Field = "Environment Name",
                    Old = existing.EnvironmentName,
                    New = request.EnvironmentName
                });
            }

            if (existing.EnvironmentUrl != request.EnvironmentUrl)
            {
                changes.Add(new ActivityFieldChange
                {
                    Field = "Environment URL",
                    Old = existing.EnvironmentUrl,
                    New = request.EnvironmentUrl
                });
            }

            if (existing.RequiresAuthentication != request.RequiresAuthentication)
            {
                changes.Add(new ActivityFieldChange
                {
                    Field = "Requires Authentication",
                    Old = existing.RequiresAuthentication,
                    New = request.RequiresAuthentication
                });
            }

            if (existing.EnableSso != request.EnableSso)
            {
                changes.Add(new ActivityFieldChange
                {
                    Field = "Enable SSO",
                    Old = existing.EnableSso,
                    New = request.EnableSso
                });
            }

            if (changes.Count > 0)
            {
                await _activityLog.UpdatedAsync(
                    "Environment",
                    request.EnvironmentId.Value,
                    request.EnvironmentName,
                    this.GetAuditUserId(),
                    this.GetAuditUserName(),
                    changes);
            }

            return Ok();
        }

        [HttpDelete("{id:int}/soft")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid EnvironmentId");

            var currentUserId = GetCurrentUserId();

            if (!currentUserId.HasValue)
                return Unauthorized();

            try
            {
                var env = await _repo.GetByIdAsync(id);

                if (env == null)
                    return NotFound();

                await _repo.SoftDeleteAsync(
                    id,
                    currentUserId.Value);

                await _activityLog.LogAsync(
                    "Environment",
                    id,
                    env.EnvironmentName,
                    "Disabled",
                    this.GetAuditUserId(),
                    this.GetAuditUserName(),
                    snapshot: new
                    {
                        environmentName = env.EnvironmentName
                    });

                return Ok(new
                {
                    Message = "Environment soft-deleted successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to disable environment {EnvironmentId}.",
                    id);

                return StatusCode(
                    500,
                    "Failed to disable environment.");
            }
        }

        // HARD DELETE
        [HttpDelete("{id:int}/hard")]
        public async Task<IActionResult> HardDelete(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid EnvironmentId");

            var env = await _repo.GetByIdAsync(id);
            if (env == null)
                return NotFound();

            try
            {
                await _repo.HardDeleteAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Delete blocked for environment {EnvironmentId}", id);
                return Conflict(GetUserMessage(ex, "This environment could not be deleted."));
            }

            await _activityLog.DeletedAsync(
                "Environment",
                id,
                env.EnvironmentName,
                this.GetAuditUserId(),
                this.GetAuditUserName(),
                new
                {
                    environmentName = env.EnvironmentName,
                    environmentUrl = env.EnvironmentUrl
                });

            return Ok(new { Message = "Environment permanently deleted" });
        }

        // ---- helpers ----

        private Guid? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(userIdClaim, out var userId)
                && userId != Guid.Empty
                ? userId
                : null;
        }

        private static string GetUserMessage(Exception ex, string fallback)
        {
            // SqlDataAccessHelper wraps SQL errors; surface the innermost RAISERROR text.
            var inner = ex;
            while (inner.InnerException != null)
                inner = inner.InnerException;
            return string.IsNullOrWhiteSpace(inner.Message) ? fallback : inner.Message;
        }
    }
}

using System.Security.Claims;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutomationAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LoginUserController : ControllerBase
    {
        private readonly ILoginUserRepository _repo;
        private readonly IActivityLogService _auditLog;
        private readonly ILogger<LoginUserController> _logger;

        public LoginUserController(ILoginUserRepository repo, IActivityLogService auditLog, ILogger<LoginUserController> logger)
        {
            _repo = repo;
            _auditLog = auditLog;
            _logger = logger;
        }

        // GET: api/LoginUser/environment/{environmentId}
        // Unfiltered - every login user for the environment, any owner. No longer
        // called by the Portal's own UI after the self-service change (Run Now/Schedule
        // and the management screen both use the ownership-filtered endpoints below
        // instead) - left in place/unused rather than removed.
        [HttpGet("environment/{environmentId:int}")]
        public async Task<IActionResult> GetByEnvironment(int environmentId)
        {
            if (environmentId <= 0)
                return BadRequest("Invalid EnvironmentId");

            return Ok(await _repo.GetByEnvironmentAsync(environmentId));
        }


        [HttpGet("environment/{environmentId:int}/mine")]
        public async Task<IActionResult> GetMineForEnvironment(
            int environmentId)
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest(
                        "Invalid EnvironmentId");
                }

                var currentUserId =
                    GetCurrentUserId();

                if (currentUserId == null)
                {
                    return Unauthorized();
                }

                var myCredentials =
                    await _repo
                        .GetByEnvironmentAndPortalUserAsync(
                            environmentId,
                            currentUserId.Value);

                return Ok(myCredentials);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load login credentials for " +
                    "EnvironmentId {EnvironmentId}",
                    environmentId);

                return StatusCode(
                    500,
                    "Failed to load login credentials.");
            }
        }

        // POST: api/LoginUser
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] LoginUserRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Password is required when creating a login user.");

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
                return Unauthorized();

            if (request.AuthenticationTypeId <= 0)
            {
                return BadRequest(
                    "AuthenticationTypeId is required.");
            }

            // Self-service: a credential is always created for the caller themselves,
            // regardless of anything the client sends - never trust the client for this.
            request.PortalUserId = currentUserId;
            request.CreatedBy = currentUserId;

            int id;
            try
            {
                id = await _repo.CreateAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create login user for environment {EnvironmentId}", request.EnvironmentId);
                return Conflict(GetUserMessage(ex, "Failed to create login user."));
            }

            return Ok(new { LoginUserId = id });
        }

        // PUT: api/LoginUser
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] LoginUserRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
                return Unauthorized();

            if (request.LoginUserId is null or <= 0)
            {
                return BadRequest(
                    "LoginUserId is required.");
            }

            if (request.AuthenticationTypeId <= 0)
            {
                return BadRequest(
                    "AuthenticationTypeId is required.");
            }

            request.ModifiedBy = currentUserId;

            var existing =    await _repo.GetByIdAsync(request.LoginUserId.Value);

            if (
                existing == null ||
                existing.PortalUserId !=
                    currentUserId.Value
            )
            {
                return Forbid();
            }

            bool updated;
            try
            {
                updated = await _repo.UpdateAsync(request, currentUserId.Value);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to update login user {LoginUserId}", request.LoginUserId);
                return Conflict(GetUserMessage(ex, "Failed to update login user."));
            }

            if (!updated)
                return Forbid();

            return Ok();
        }

        // DELETE: api/LoginUser/{id}/soft
        [HttpDelete("{id:int}/soft")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
                return Unauthorized();

            var existing = await _repo.GetByIdAsync(id);
            var disabled = await _repo.SoftDeleteAsync(id, currentUserId.Value, currentUserId);
            if (!disabled)
                return Forbid();

            return Ok(new { Message = "Login user disabled successfully" });
        }

        // DELETE: api/LoginUser/{id}/hard
        [HttpDelete("{id:int}/hard")]
        public async Task<IActionResult> HardDelete(int id)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
                return Unauthorized();

            var existing = await _repo.GetByIdAsync(id);

            bool deleted;
            try
            {
                deleted = await _repo.HardDeleteAsync(id, currentUserId.Value);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Delete blocked for login user {LoginUserId}", id);
                return Conflict(GetUserMessage(ex, "This login user could not be deleted."));
            }

            if (!deleted)
                return Forbid();

            return Ok(new { Message = "Login user permanently deleted" });
        }

        // GET: api/LoginUser/{id}/credentials
        // The only endpoint that ever returns a decrypted password - only ever called by
        // an isolated test process's service JWT (ServiceTokenGenerator mints tokens with
        // NameIdentifier "0"/Name "TestRunner"), never by the Portal's own regular UI
        // flows even though those flows also carry a valid, [Authorize]-satisfying token.
        [HttpGet("{id:int}/credentials")]
        public async Task<IActionResult> GetCredentials(int id)
        {
            if (!IsServiceToken())
                return Forbid();

            var credentials = await _repo.GetCredentialsAsync(id);
            return credentials == null ? NotFound() : Ok(credentials);
        }

        // GET: api/LoginUser/resolve?environmentId={id}&role={role}
        // Used only by BaseFeatureFixture.LoginByProfile's mid-test role-switch (e.g.
        // TC.Registration logging in as a different role partway through a test) - a
        // genuinely different, unattended use case from the initial Run Now/Schedule
        // login. Same service-token-only protection as GetCredentials, since this also
        // returns a decrypted password.
        [HttpGet("resolve")]
        public async Task<IActionResult> ResolveByRole([FromQuery] int environmentId, [FromQuery] string role)
        {
            if (environmentId <= 0 || string.IsNullOrWhiteSpace(role))
                return BadRequest("environmentId and role are required");

            if (!IsServiceToken())
                return Forbid();

            var credentials = await _repo.ResolveByRoleAsync(environmentId, role);
            return credentials == null ? NotFound() : Ok(credentials);
        }

        // ---- helpers ----

        private bool IsServiceToken()
        {
            var nameIdentifier = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var name = User.FindFirstValue(ClaimTypes.Name);
            return nameIdentifier == "0" && name == "TestRunner";
        }

        private Guid? GetCurrentUserId()
        {
            return Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId)
                    ? userId
                    : null;
        }

        private static string GetUserMessage(Exception ex, string fallback)
        {
            var inner = ex;
            while (inner.InnerException != null)
                inner = inner.InnerException;
            return string.IsNullOrWhiteSpace(inner.Message) ? fallback : inner.Message;
        }

        [HttpGet("authentication-types")]
        public async Task<IActionResult>
    GetAuthenticationTypes()
        {
            try
            {
                var results =
                    await _repo
                        .GetAuthenticationTypesAsync();

                return Ok(results);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve authentication types.");

                return StatusCode(
                    500,
                    "Failed to retrieve authentication types.");
            }
        }

        [HttpGet("environment/{environmentId:int}/credential/{loginUserId:int}/releases")]
        public async Task<IActionResult>
            GetCredentialReleases(
                int environmentId,
                int loginUserId)
        {
            try
            {
                if (
                    environmentId <= 0 ||
                    loginUserId <= 0
                )
                {
                    return BadRequest(
                        "EnvironmentId and LoginUserId must be valid.");
                }

                var currentUserId =
                    GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                var loginUser =
                    await _repo.GetByIdAsync(
                        loginUserId);

                if (loginUser == null)
                {
                    return NotFound(
                        "The selected credential was not found.");
                }

                if (
                    loginUser.EnvironmentId !=
                    environmentId
                )
                {
                    return BadRequest(
                        "The selected credential does not belong " +
                        "to the selected environment.");
                }

                var releases =
                    await _repo
                        .GetCredentialReleasesAsync(
                            environmentId,
                            loginUserId);

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve releases for " +
                    "LoginUserId {LoginUserId}.",
                    loginUserId);

                return StatusCode(
                    500,
                    "Failed to retrieve releases.");
            }
        }

        [HttpGet("test-case-assignments")]
        public async Task<IActionResult> GetTestCaseAssignments(
            [FromQuery] int environmentId,
            [FromQuery] int releaseId,
            [FromQuery] int loginUserId)
        {
            try
            {
                if (
                    environmentId <= 0 ||
                    releaseId <= 0 ||
                    loginUserId <= 0
                )
                {
                    return BadRequest(
                        "EnvironmentId, ReleaseId, and " +
                        "LoginUserId are required.");
                }

                var currentUserId =
                    GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                var loginUser =
                    await _repo.GetByIdAsync(
                        loginUserId);

                if (loginUser == null)
                {
                    return NotFound(
                        "The selected credential was not found.");
                }

                if (
                    loginUser.EnvironmentId !=
                    environmentId
                )
                {
                    return BadRequest(
                        "The selected credential does not belong " +
                        "to the selected environment.");
                }

                var assignments =
                    await _repo
                        .GetTestCaseAssignmentsAsync(
                            environmentId,
                            releaseId,
                            loginUserId,
                            currentUserId.Value);

                return Ok(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve credential assignments " +
                    "for LoginUserId {LoginUserId}.",
                    loginUserId);

                return StatusCode(
                    500,
                    GetUserMessage(
                        ex,
                        "Failed to retrieve test case assignments."));
            }
        }

        [HttpPut("{loginUserId:int}/test-case-assignments")]        
        public async Task<IActionResult> SaveTestCaseAssignments(
            int loginUserId,
            [FromBody] LoginUserTestCaseAssignmentRequest request)
        {
            try
            {
                if (
                    request == null ||
                    !ModelState.IsValid
                )
                {
                    return BadRequest(ModelState);
                }

                if (loginUserId <= 0)
                {
                    return BadRequest(
                        "LoginUserId must be valid.");
                }

                if (
                    request.LoginUserId !=
                    loginUserId
                )
                {
                    return BadRequest(
                        "Route LoginUserId does not match " +
                        "the request LoginUserId.");
                }

                var currentUserId =
                    GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                var loginUser =
                    await _repo.GetByIdAsync(
                        loginUserId);

                if (loginUser == null)
                {
                    return NotFound(
                        "The selected credential was not found.");
                }

                if (
                    loginUser.EnvironmentId !=
                    request.EnvironmentId
                )
                {
                    return BadRequest(
                        "The selected credential does not belong " +
                        "to the selected environment.");
                }

                if (!loginUser.IsActive)
                {
                    return BadRequest(
                        "Inactive credentials cannot be assigned " +
                        "to test cases.");
                }

                request.AssignmentTestCaseIds =
                    request.AssignmentTestCaseIds
                        .Where(id => id > 0)
                        .Distinct()
                        .ToList();

                request.PrimaryAssignmentTestCaseIds =
                    request.PrimaryAssignmentTestCaseIds
                        .Where(id => id > 0)
                        .Distinct()
                        .ToList();

                /*
                 * Every primary assignment must also include
                 * the selected credential.
                 */
                var invalidPrimaryIds =
                    request.PrimaryAssignmentTestCaseIds
                        .Except(
                            request.AssignmentTestCaseIds)
                        .ToList();

                if (invalidPrimaryIds.Count > 0)
                {
                    return BadRequest(
                        "A credential cannot be primary for a test " +
                        "case assignment unless it is also assigned " +
                        "to that test case.");
                }

                await _repo.SaveTestCaseAssignmentsAsync(
                    request,
                    currentUserId.Value,
                    currentUserId.Value);

                return Ok(
                    new
                    {
                        Message =
                            "Credential assignments saved successfully.",

                        AssignedCount =
                            request.AssignmentTestCaseIds.Count,

                        PrimaryCount =
                            request.PrimaryAssignmentTestCaseIds.Count
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to save test case credential " +
                    "assignments for LoginUserId {LoginUserId}.",
                    loginUserId);

                return Conflict(
                    GetUserMessage(
                        ex,
                        "Failed to save credential assignments."));
            }
        }

        [HttpGet("environment/{environmentId:int}/configuration-summary")]
        public async Task<IActionResult> GetConfigurationSummary(
            int environmentId)
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest(
                        "Invalid EnvironmentId.");
                }

                var currentUserId =
                    GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                var summary =
                    await _repo
                        .GetConfigurationSummaryAsync(
                            environmentId,
                            currentUserId.Value);

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve credential configuration " +
                    "summary for EnvironmentId {EnvironmentId}.",
                    environmentId);

                return StatusCode(
                    500,
                    "Failed to retrieve credential summary.");
            }
        }

        [HttpGet("test-case-assignment/{testCaseAssignmentId:int}/credentials")]
        public async Task<IActionResult> GetCredentialsByTestCaseAssignment(
            int testCaseAssignmentId,
            [FromQuery] string? role = null)
        {
            try
            {
                if (testCaseAssignmentId <= 0)
                {
                    return BadRequest(
                        "TestCaseAssignmentId must be valid.");
                }

                /*
                 * Credentials include the decrypted password,
                 * so only the TestRunner service token may call
                 * this endpoint.
                 */
                if (!IsServiceToken())
                {
                    return Forbid();
                }

                var credentials =
                    await _repo
                        .GetCredentialsByTestCaseAssignmentAsync(
                            testCaseAssignmentId,
                            role);

                if (credentials == null)
                {
                    return NotFound(
                        string.IsNullOrWhiteSpace(role)
                            ? "No primary credential is assigned to this test case."
                            : $"No active credential with role '{role}' is assigned to this test case.");
                }

                return Ok(credentials);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed resolving credentials for " +
                    "TestCaseAssignmentId {TestCaseAssignmentId}, " +
                    "Role {Role}.",
                    testCaseAssignmentId,
                    role);

                return StatusCode(
                    500,
                    "Failed to resolve test case credentials.");
            }
        }

        [HttpGet("roles")]
        public async Task<IActionResult> GetLoginUserRoles()
        {
            try
            {
                var results =
                    await _repo
                        .GetLoginUserRolesAsync();

                return Ok(results);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to retrieve login user roles.");

                return StatusCode(
                    500,
                    "Failed to retrieve login user roles.");
            }
        }
    }
}

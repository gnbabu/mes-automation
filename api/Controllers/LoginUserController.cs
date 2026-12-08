using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.TestRunner;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Data.Interfaces;
using System.Security.Claims;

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
        private readonly IConfiguration _configuration;

        private readonly LoginAliasAssignmentStatusService _assignmentStatusService;

        private readonly ILoginCredentialStore _credentialStore;

        public LoginUserController(
            ILoginUserRepository repo, 
            IActivityLogService auditLog, 
            ILogger<LoginUserController> logger,
            ILoginCredentialStore credentialStore,
            LoginAliasAssignmentStatusService assignmentStatusService,
            IConfiguration configuration)
        {
            _repo = repo;
            _auditLog = auditLog;
            _logger = logger;
            _credentialStore = credentialStore;
            _configuration = configuration;
            _assignmentStatusService = assignmentStatusService;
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

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] LoginUserRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(
                    "Password is required when creating a login user.");

            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Unauthorized();

            if (request.AuthenticationTypeId <= 0)
                return BadRequest(
                    "AuthenticationTypeId is required.");

            // Resolve authentication type from database.
            var authenticationTypes =
                await _repo.GetAuthenticationTypesAsync();

            var authenticationType =
                authenticationTypes.FirstOrDefault(x =>
                    x.AuthenticationTypeId ==
                    request.AuthenticationTypeId);

            if (authenticationType == null ||
                !authenticationType.IsActive)
            {
                return BadRequest(
                    "Invalid authentication type.");
            }

            bool isIop = string.Equals(
                authenticationType.AuthenticationTypeName,
                "OHID IOP",
                StringComparison.OrdinalIgnoreCase);

            if (isIop &&
                string.IsNullOrWhiteSpace(request.TotpSecret))
            {
                return BadRequest(
                    "TOTP secret is required for OHID IOP.");
            }

            // Self-service ownership.
            request.PortalUserId = currentUserId;
            request.CreatedBy = currentUserId;

            int loginUserId = 0;
            string? secretId = null;

            try
            {
                /*
                 * Step 1: Create SQL record.
                 *
                 * IMPORTANT:
                 * CreateAsync must no longer persist Password.
                 */
                loginUserId =
                    await _repo.CreateAsync(request);

                /*
                 * Step 2: Build AWS secret name.
                 */
                secretId =
                    BuildLoginUserSecretName(loginUserId);

                /*
                 * Step 3: Prepare secret payload.
                 */
                var secret = new LoginUserSecret
                {
                    Password = request.Password!,

                    TotpSecret = isIop
                        ? request.TotpSecret
                        : null
                };

                /*
                 * Step 4: Create AWS secret.
                 */
                secretId = await _credentialStore.CreateAsync(
                    secretId,
                    secret);

                /*
                 * Step 5: Save AWS secret reference in SQL.
                 */
                await _repo.UpdateSecretIdAsync(
                    loginUserId,
                    secretId,
                    currentUserId.Value);

                return Ok(new
                {
                    LoginUserId = loginUserId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to create login credential for EnvironmentId {EnvironmentId}",
                    request.EnvironmentId);

                /*
                 * Do not return AWS exception details to Angular.
                 */
                return StatusCode(
                    500,
                    "Failed to create login credential.");
            }
        }

        // PUT: api/LoginUser
        [HttpPut]
        public async Task<IActionResult> Update(
            [FromBody] LoginUserRequestDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var currentUserId = GetCurrentUserId();

            if (!currentUserId.HasValue)
                return Unauthorized();

            if (request.LoginUserId is null or <= 0)
                return BadRequest("LoginUserId is required.");

            if (request.AuthenticationTypeId is not (1 or 2))
                return BadRequest("Invalid authentication type.");

            var loginUserId = request.LoginUserId.Value;

            var existing = await _repo.GetByIdAsync(loginUserId);

            if (existing == null ||
                existing.PortalUserId != currentUserId.Value)
            {
                return Forbid();
            }

            var passwordChanged =
                !string.IsNullOrWhiteSpace(request.Password);

            var totpChanged =
                !string.IsNullOrWhiteSpace(request.TotpSecret);

            var authenticationChanged =
                existing.AuthenticationTypeId !=
                request.AuthenticationTypeId;

            var updateSecret =
                passwordChanged ||
                totpChanged ||
                authenticationChanged;

            try
            {
                string? secretId = null;
                LoginUserSecret? existingSecret = null;
                LoginUserSecret? updatedSecret = null;

                if (updateSecret)
                {
                    secretId =
                        await _repo.GetSecretIdAsync(loginUserId);

                    if (string.IsNullOrWhiteSpace(secretId))
                    {
                        return Conflict(
                            "The login credential has no configured secret.");
                    }

                    existingSecret =
                        await _credentialStore.GetAsync(secretId);

                    if (existingSecret == null)
                    {
                        return Conflict(
                            "The existing credential secret could not be retrieved.");
                    }

                    updatedSecret = new LoginUserSecret
                    {
                        Password = passwordChanged
                            ? request.Password!.Trim()
                            : existingSecret.Password,

                        TotpSecret = request.AuthenticationTypeId == 2
                            ? totpChanged
                                ? request.TotpSecret!.Trim()
                                : existingSecret.TotpSecret
                            : null
                    };

                    if (string.IsNullOrWhiteSpace(
                        updatedSecret.Password))
                    {
                        return BadRequest(
                            "Password is required.");
                    }

                    if (request.AuthenticationTypeId == 2 &&
                        string.IsNullOrWhiteSpace(
                            updatedSecret.TotpSecret))
                    {
                        return BadRequest(
                            "TOTP secret is required for OHID IOP.");
                    }
                }

                request.ModifiedBy = currentUserId.Value;

                /*
                 * Update SQL first.
                 */
                var updated =
                    await _repo.UpdateAsync(
                        request,
                        currentUserId.Value);

                if (!updated)
                    return Forbid();

                /*
                 * Update credential storage only
                 * when secret information changes.
                 */
                if (updateSecret)
                {
                    await _credentialStore.UpdateAsync(
                        secretId!,
                        updatedSecret!);
                }

                return Ok(new
                {
                    Message = "Login credential updated successfully."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed updating LoginUserId {LoginUserId}.",
                    loginUserId);

                return StatusCode(
                    500,
                    "Failed to update login credential.");
            }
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
            if (id <= 0)
            {
                return BadRequest("Invalid LoginUserId.");
            }

            var currentUserId = GetCurrentUserId();

            if (!currentUserId.HasValue)
            {
                return Unauthorized();
            }

            var existing = await _repo.GetByIdAsync(id);

            if (existing == null)
            {
                return NotFound(
                    "The selected login credential was not found.");
            }

            if (existing.PortalUserId != currentUserId.Value)
            {
                return Forbid();
            }

            string? secretId;

            try
            {
                /*
                 * Retrieve the secret reference before
                 * deleting the SQL record.
                 */
                secretId = await _repo.GetSecretIdAsync(id);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed retrieving secret reference for LoginUserId {LoginUserId}.",
                    id);

                return StatusCode(
                    500,
                    "Failed to retrieve credential configuration.");
            }

            bool deleted;

            try
            {
                /*
                 * Delete SQL record first.
                 *
                 * Existing stored procedure controls
                 * whether deletion is permitted.
                 */
                deleted = await _repo.HardDeleteAsync(
                    id,
                    currentUserId.Value);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "SQL deletion blocked for LoginUserId {LoginUserId}.",
                    id);

                return Conflict(
                    GetUserMessage(
                        ex,
                        "This login credential could not be deleted."));
            }

            if (!deleted)
            {
                return Forbid();
            }

            /*
             * SQL deletion succeeded.
             *
             * Clean up the associated secret.
             */
            if (!string.IsNullOrWhiteSpace(secretId))
            {
                try
                {
                    await _credentialStore.DeleteAsync(secretId);
                }
                catch (Exception ex)
                {
                    /*
                     * Do not report SQL deletion as failed
                     * after it has already succeeded.
                     *
                     * A cleanup worker can retry orphaned
                     * secret deletion later.
                     */
                    _logger.LogWarning(
                        ex,
                        "Credential deleted from SQL, but secret cleanup failed. " +
                        "LoginUserId={LoginUserId}, SecretId={SecretId}.",
                        id,
                        secretId);
                }
            }

            return Ok(new
            {
                Message = "Login credential permanently deleted."
            });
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

        private string BuildLoginUserSecretName(int loginUserId)
        {
            var prefix =
                _configuration["CredentialStorage:Prefix"];

            if (string.IsNullOrWhiteSpace(prefix))
            {
                throw new InvalidOperationException(
                    "CredentialStorage:Prefix is not configured.");
            }

            return $"{prefix.TrimEnd('/')}/{loginUserId}";
        }

        [HttpGet("test-case-assignment/{testCaseAssignmentId:int}/required-logins")]
        public async Task<IActionResult> GetRequiredLogins(int testCaseAssignmentId)
        {
            try
            {
                if (testCaseAssignmentId <= 0)
                {
                    return BadRequest(
                        "TestCaseAssignmentId must be valid.");
                }

                var currentUserId = GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                /*
                 * Step 1:
                 * Retrieve TestSuite DLL metadata from SQL.
                 *
                 * The repository restricts access to
                 * test cases assigned to this portal user.
                 */
                var metadata =
                    await _repo.GetRequiredLoginMetadataAsync(
                        testCaseAssignmentId,
                        currentUserId.Value);

                if (metadata == null)
                {
                    return NotFound(
                        "Test case assignment was not found.");
                }

                /*
                 * Step 2:
                 * Discover required login aliases using
                 * NUnit.Engine.
                 */
                var requiredLogins =
                    RequiredLoginDiscoveryService.Discover(
                        metadata);

                /*
                 * Step 3:
                 * Build the response.
                 */
                /*
                 * Retrieve saved login alias mappings.
                 */
                var assignedLogins =
                    (await _repo.GetAssignedLoginAliasesAsync(
                        testCaseAssignmentId,
                        currentUserId.Value))
                    .ToList();

                /*
                 * Build lookup by alias.
                 *
                 * Only active accounts count as assigned.
                 */
                var assignedLookup = assignedLogins
                    .Where(x => x.IsActive)
                    .GroupBy(
                        x => x.LoginAlias,
                        StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(
                        x => x.Key,
                        x => x.First(),
                        StringComparer.OrdinalIgnoreCase);

                /*
                 * Match discovered aliases against
                 * configured login accounts.
                 */
                var loginAssignments = requiredLogins
                    .Select(alias =>
                    {
                        assignedLookup.TryGetValue(
                            alias,
                            out var assigned);

                        return new RequiredLoginAssignmentModel
                        {
                            Alias = alias,

                            LoginUserId =
                                assigned?.LoginUserId,

                            UserName =
                                assigned?.UserName,

                            UserRole =
                                assigned?.UserRole,

                            IsAssigned =
                                assigned != null
                        };
                    })
                    .ToList();

                /*
                 * Calculate completion.
                 */
                var requiredCount = loginAssignments.Count;

                var assignedCount = loginAssignments
                    .Count(x => x.IsAssigned);

                var remainingCount =
                    requiredCount - assignedCount;

                var response = new RequiredLoginResponseModel
                {
                    TestCaseAssignmentId =
                        metadata.TestCaseAssignmentId,

                    TestCaseId =
                        metadata.TestCaseId,

                    TestCaseName =
                        metadata.TestCaseName,

                    RequiredLoginCount =
                        requiredCount,

                    AssignedLoginCount =
                        assignedCount,

                    RemainingLoginCount =
                        remainingCount,

                    IsComplete =
                        remainingCount == 0,

                    RequiredLogins =
                        loginAssignments
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed discovering required logins for " +
                    "TestCaseAssignmentId {TestCaseAssignmentId}.",
                    testCaseAssignmentId);

                return StatusCode(
                    500,
                    "Failed to discover required login aliases.");
            }
        }

        [HttpPut("test-case-assignment/{testCaseAssignmentId:int}/login-bindings")]
        public async Task<IActionResult> SaveLoginBindings(
            int testCaseAssignmentId,
            [FromBody] SaveLoginAliasAssignmentsRequest request)
        {
            try
            {
                if (testCaseAssignmentId <= 0)
                {
                    return BadRequest(
                        "TestCaseAssignmentId must be valid.");
                }

                if (request == null || request.Bindings == null)
                {
                    return BadRequest(
                        "Login bindings are required.");
                }

                var currentUserId = GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                /*
                 * Step 1:
                 * Retrieve authorized test case metadata.
                 */
                var metadata =
                    await _repo.GetRequiredLoginMetadataAsync(
                        testCaseAssignmentId,
                        currentUserId.Value);

                if (metadata == null)
                {
                    return NotFound(
                        "Test case assignment was not found.");
                }

                /*
                 * Step 2:
                 * Discover aliases declared by the test.
                 */
                var requiredLogins =
                    RequiredLoginDiscoveryService.Discover(
                        metadata);

                var requiredAliasSet =
                    new HashSet<string>(
                        requiredLogins,
                        StringComparer.OrdinalIgnoreCase);

                /*
                 * Step 3:
                 * Validate submitted aliases and accounts.
                 */
                var bindings = request.Bindings
                    .Select(x => new LoginAliasAssignmentItem
                    {
                        Alias = x.Alias?.Trim() ?? string.Empty,
                        LoginUserId = x.LoginUserId
                    })
                    .ToList();

                if (bindings.Any(x =>
                    string.IsNullOrWhiteSpace(x.Alias) ||
                    x.LoginUserId <= 0 ||
                    x.Alias.Length > 100))
                {
                    return BadRequest(
                        "Each binding must contain a valid alias " +
                        "and LoginUserId.");
                }

                /*
                 * Each alias can appear only once.
                 */
                if (bindings
                    .GroupBy(
                        x => x.Alias,
                        StringComparer.OrdinalIgnoreCase)
                    .Any(group => group.Count() > 1))
                {
                    return BadRequest(
                        "Duplicate login aliases are not allowed.");
                }

                /*
                 * Only aliases declared by the test case
                 * may be configured.
                 */
                var unknownAliases = bindings
                    .Where(x => !requiredAliasSet.Contains(x.Alias))
                    .Select(x => x.Alias)
                    .ToList();

                if (unknownAliases.Count > 0)
                {
                    return BadRequest(
                        "Unknown login aliases: " +
                        string.Join(", ", unknownAliases));
                }

                /*
                 * Step 4:
                 * Save mappings.
                 *
                 * The stored procedure validates:
                 * - Account ownership
                 * - Environment
                 * - Active status
                 */
                await _repo.SaveLoginAliasAssignmentsAsync(
                    testCaseAssignmentId,
                    currentUserId.Value,
                    currentUserId.Value,
                    bindings);

                /*
                 * Step 5:
                 * Return save confirmation.
                 */
                return Ok(new
                {
                    Message = "Login bindings saved successfully.",
                    TestCaseAssignmentId = testCaseAssignmentId,
                    RequiredLoginCount = requiredAliasSet.Count,
                    AssignedLoginCount = bindings.Count,
                    RemainingLoginCount =
                        requiredAliasSet.Count - bindings.Count,
                    IsComplete =
                        requiredAliasSet.Count == bindings.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed saving login bindings for " +
                    "TestCaseAssignmentId {TestCaseAssignmentId}.",
                    testCaseAssignmentId);

                return StatusCode(
                    500,
                    "Failed to save login bindings.");
            }
        }


        [HttpGet("environment/{environmentId:int}/releases")]
        public async Task<IActionResult> GetAssignmentReleases(
            int environmentId)
        {
            try
            {
                if (environmentId <= 0)
                {
                    return BadRequest(
                        "EnvironmentId must be valid.");
                }

                var currentUserId = GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                var releases =
                    await _repo.GetAssignmentReleasesAsync(
                        environmentId,
                        currentUserId.Value);

                return Ok(releases);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed retrieving assignment releases for " +
                    "EnvironmentId {EnvironmentId}.",
                    environmentId);

                return StatusCode(
                    500,
                    "Failed to retrieve assignment releases.");
            }
        }
        [HttpGet("assignments-by-release")]
        public async Task<IActionResult> GetAssignmentsByRelease(
            [FromQuery] int environmentId,
            [FromQuery] int releaseId,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null)
        {
            try
            {
                if (environmentId <= 0 || releaseId <= 0)
                {
                    return BadRequest(
                        "EnvironmentId and ReleaseId must be valid.");
                }

                if (pageNumber <= 0 || pageSize < 1 || pageSize > 100)
                {
                    return BadRequest(
                        "Invalid pagination parameters.");
                }

                var currentUserId = GetCurrentUserId();

                if (!currentUserId.HasValue)
                {
                    return Unauthorized();
                }

                var result =
                    await _repo.GetAssignmentsByReleaseAsync(
                        environmentId,
                        releaseId,
                        currentUserId.Value,
                        pageNumber,
                        pageSize,
                        search);

                /*
                 * Populate login assignment status for
                 * the current page only.
                 */
                await _assignmentStatusService.PopulateStatusesAsync(
                    result.Items,
                    currentUserId.Value);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed retrieving paginated test case assignments. " +
                    "EnvironmentId={EnvironmentId}, ReleaseId={ReleaseId}",
                    environmentId,
                    releaseId);

                return StatusCode(
                    500,
                    "Failed to retrieve test case assignments.");
            }
        }

        // GET: api/LoginUser/test-case-assignment/{id}/resolve-alias?alias=TechAdmin
        //
        // Resolves a declared login alias to the explicitly assigned
        // login account and retrieves its credentials from AWS Secrets Manager.
        //
        // Only the TestRunner service token can access this endpoint.

        [HttpGet("test-case-assignment/{testCaseAssignmentId:int}/resolve-alias")]
        public async Task<IActionResult> ResolveLoginAlias(
            int testCaseAssignmentId,
            [FromQuery] string alias)
        {
            if (!IsServiceToken())
            {
                return Forbid();
            }

            if (testCaseAssignmentId <= 0)
            {
                return BadRequest(
                    "TestCaseAssignmentId must be valid.");
            }

            if (string.IsNullOrWhiteSpace(alias) ||
                alias.Trim().Length > 100)
            {
                return BadRequest(
                    "A valid login alias is required.");
            }

            try
            {
                /*
                 * Step 1:
                 * Resolve the login alias using the assignment mapping.
                 *
                 * SQL validates:
                 * - Active assignment
                 * - Active login account
                 * - Matching environment
                 * - Account ownership
                 */
                var mapping =
                    await _repo.ResolveLoginAliasAsync(
                        testCaseAssignmentId,
                        alias.Trim());

                if (mapping == null)
                {
                    return NotFound(
                        "No active login account is assigned to this alias.");
                }

                /*
                 * Step 2:
                 * Retrieve the AWS secret reference.
                 */
                var secretId =
                    await _repo.GetSecretIdAsync(
                        mapping.LoginUserId);

                if (string.IsNullOrWhiteSpace(secretId))
                {
                    _logger.LogWarning(
                        "AWS secret reference missing for LoginUserId {LoginUserId}.",
                        mapping.LoginUserId);

                    return StatusCode(
                        500,
                        "The assigned login account has no configured secret.");
                }

                /*
                 * Step 3:
                 * Retrieve credentials from AWS Secrets Manager.
                 */
                var secret = await _credentialStore.GetAsync(secretId);

                if (secret == null ||
                    string.IsNullOrWhiteSpace(secret.Password))
                {
                    _logger.LogWarning(
                        "Credential secret unavailable for LoginUserId {LoginUserId}.",
                        mapping.LoginUserId);

                    return StatusCode(
                        500,
                        "The assigned login credentials are unavailable.");
                }

                if (mapping.AuthenticationTypeId != 1 &&
                    mapping.AuthenticationTypeId != 2)
                {
                    return StatusCode(
                        500,
                        "Unsupported login authentication type.");
                }

                if (mapping.AuthenticationTypeId == 2 &&
                    string.IsNullOrWhiteSpace(secret.TotpSecret))
                {
                    return StatusCode(
                        500,
                        "TOTP secret is missing for the IOP account.");
                }

                /*
                 * Step 4:
                 * Return credentials to the authorized TestRunner.
                 *
                 * Never log the password or TOTP secret.
                 */
                Response.Headers.CacheControl = "no-store";

                return Ok(new LoginAliasCredentialsResponse
                {
                    LoginUserId = mapping.LoginUserId,

                    UserName = mapping.UserName,

                    Password = secret.Password,

                    TotpSecret = mapping.AuthenticationTypeId == 2
                        ? secret.TotpSecret
                        : null,

                    AuthenticationTypeId = mapping.AuthenticationTypeId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed resolving login alias for TestCaseAssignmentId {TestCaseAssignmentId}.",
                    testCaseAssignmentId);

                return StatusCode(
                    500,
                    "Failed to resolve login credentials.");
            }
        }
    }
}

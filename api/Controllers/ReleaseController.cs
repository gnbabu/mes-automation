using AutomationAPI.Repositories;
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
    public class ReleaseController : ControllerBase
    {
        private readonly IReleaseRepository _repo;
        private readonly IEnvironmentRepository _envRepo;
        private readonly IReleaseFileService _fileService;
        private readonly IReleaseReadinessService _readinessService;
        private readonly ITestSuitesRepository _testSuitesRepository;
        private readonly IActivityLogService _auditLog;
        private readonly ILogger<ReleaseController> _logger;
        private readonly IConfiguration _configuration;

        public ReleaseController(
            IReleaseRepository repo,
            IEnvironmentRepository envRepo,
            IReleaseFileService fileService,
            IReleaseReadinessService readinessService,
            ITestSuitesRepository testSuitesRepository,
            IActivityLogService auditLog,
            ILogger<ReleaseController> logger,
            IConfiguration configuration)
        {
            _repo = repo;
            _envRepo = envRepo;
            _fileService = fileService;
            _readinessService = readinessService;
            _testSuitesRepository = testSuitesRepository;
            _auditLog = auditLog;
            _logger = logger;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var releases = (await _repo.GetAllAsync()).ToList();
            foreach (var r in releases)
                await PopulateFolderInfoAsync(r);
            return Ok(releases);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var release = await _repo.GetByIdAsync(id);
            if (release == null)
                return NotFound();
            await PopulateFolderInfoAsync(release);
            return Ok(release);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ReleaseRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.ReleaseName))
                return BadRequest("Release Name is required.");
            if (string.IsNullOrWhiteSpace(request.Version))
                return BadRequest("Version is required.");
            if (!request.EnvironmentId.HasValue || request.EnvironmentId <= 0)
                return BadRequest("Environment is required.");

            // Environment must exist and be active (source of truth = Environment Management)
            var env = await _envRepo.GetByIdAsync(request.EnvironmentId.Value);
            if (env == null)
                return BadRequest("Selected environment does not exist.");
            if (!env.IsActive)
                return BadRequest("Selected environment is not active.");

            request.CreatedBy = string.IsNullOrWhiteSpace(request.CreatedBy)
                ? (User.Identity?.Name ?? "system")
                : request.CreatedBy;

            // Insert first: the folder name embeds ReleaseId, which only exists after insert.
            int newId;
            try
            {
                newId = await _repo.CreateAsync(request);

                if (request.TestSuiteIds?.Any() == true)
                {
                    await _repo.AddTestSuitesAsync(
                        newId,
                        request.TestSuiteIds,
                        request.CreatedBy ?? "system");
                }

                if (request.TestCaseIds?.Any() == true)
                {
                    await _repo.AddTestCasesAsync(
                        newId,
                        request.TestCaseIds,
                        request.CreatedBy ?? "system");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create release {ReleaseName}", request.ReleaseName);
                return Conflict("A release with the same Name, Version and Environment already exists.");
            }

            // Create the folder now; if this fails, compensate by removing the row so the
            // caller never sees a falsely-successful Release creation.
            try
            {
                var folderPath = _fileService.ResolveReleaseFolderPath(env.EnvironmentName, newId, request.ReleaseName, request.Version);
                _fileService.CreateReleaseFolder(folderPath);
                await _repo.SetFolderPathAsync(newId, folderPath);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create release folder for ReleaseId {ReleaseId} ({ReleaseName} {Version})", newId, request.ReleaseName, request.Version);

                try
                {
                    await _repo.DeleteAsync(newId, request.CreatedBy ?? "system");
                }
                catch (Exception cleanupEx)
                {
                    _logger.LogError(cleanupEx, "Failed to roll back Release {ReleaseId} after folder creation failure", newId);
                }

                return StatusCode(500, "Failed to create the release folder. The release was not created.");
            }

            var created = await _repo.GetByIdAsync(newId);
            await PopulateFolderInfoAsync(created);


            return Ok(created);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ReleaseRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.ReleaseName))
                return BadRequest("Release Name is required.");

            request.ReleaseId = id;

            var existing = await _repo.GetByIdAsync(id);
            if (existing == null)
                return NotFound();

            // Identity fields (Name/Version/Environment) are baked into the release folder
            // path and any test results already recorded against this release, so they can
            // only change while the release is still in Draft (before activation).
            var isDraft = (existing.ReleaseLifecycle ?? string.Empty).Equals("Draft", StringComparison.OrdinalIgnoreCase);
            if (!isDraft)
            {
                var nameChanged = !string.Equals(request.ReleaseName.Trim(), existing.ReleaseName, StringComparison.Ordinal);
                var versionChanged = !string.IsNullOrWhiteSpace(request.Version) &&
                    !string.Equals(request.Version.Trim(), existing.Version, StringComparison.Ordinal);
                var envChanged = request.EnvironmentId.HasValue && request.EnvironmentId.Value != existing.EnvironmentId;

                if (nameChanged || versionChanged || envChanged)
                    return BadRequest("Release Name, Version and Environment can only be changed while the release is in Draft state.");
            }

            if (request.EnvironmentId.HasValue)
            {
                var env = await _envRepo.GetByIdAsync(request.EnvironmentId.Value);
                if (env == null)
                    return BadRequest("Selected environment does not exist.");
                if (isDraft && !env.IsActive)
                    return BadRequest("Selected environment is not active.");
            }

            request.ModifiedBy = string.IsNullOrWhiteSpace(request.ModifiedBy)
                ? (User.Identity?.Name ?? "system")
                : request.ModifiedBy;

            // The release folder is never renamed on update; it stays tied to the ReleaseId
            // assigned at creation time.
            try
            {
                await _repo.UpdateAsync(request);

                await _repo.SyncReleaseTestSuitesAsync(
                    id,
                    request.TestSuiteIds ?? [],
                    request.ModifiedBy ?? "system");

                await _repo.SyncReleaseTestCasesAsync(
                    id,
                    request.TestCaseIds ?? [],
                    request.ModifiedBy ?? "system");

            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to update release {ReleaseId}", id);
                return Conflict("A release with the same Name, Version and Environment already exists.");
            }

            var updated = await _repo.GetByIdAsync(id);
            await PopulateFolderInfoAsync(updated);

            var isActiveChanged = request.IsActive.HasValue && request.IsActive.Value != existing.IsActive;
            var entityName = $"{existing.ReleaseName} v{existing.Version}";

            return Ok(updated);
        }

        [HttpPost("{id:int}/toggle-status")]
        public async Task<IActionResult> ToggleStatus(
            int id)
        {
            try
            {
                await _repo.ToggleStatusAsync(
                    id,
                    User.Identity?.Name ?? "system");

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error toggling ReleaseId {ReleaseId}",
                    id);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    "An error occurred while updating release status.");
            }
        }


        // Permanent delete: only allowed while still in Draft (nothing of value to lose
        // yet � no activation, no test history). Once a release progresses past Draft,
        // use Deactivate (soft delete, via Update with IsActive=false) instead so its
        // folder/results/sign-off history is preserved.
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, string modifiedBy)
        {
            var release = await _repo.GetByIdAsync(id);
            if (release == null)
                return NotFound();

            if (!(release.ReleaseLifecycle ?? string.Empty).Equals("Draft", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only Draft releases can be permanently deleted. Deactivate this release instead.");

            try
            {
                await _repo.DeleteAsync(id, modifiedBy);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete release {ReleaseId}", id);
                return Conflict("Cannot delete: this release has associated test assignments or other linked data.");
            }

            if (!string.IsNullOrWhiteSpace(release.ReleaseFolderPath))
            {
                try
                {
                    _fileService.DeleteReleaseFolder(release.ReleaseFolderPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Release {ReleaseId} was deleted, but its folder could not be removed", id);
                }
            }


            return Ok(new { Message = "Release deleted successfully." });
        }

        [HttpGet("{id:int}/readiness")]
        public async Task<IActionResult> GetReadiness(int id)
        {
            var release = await _repo.GetByIdAsync(id);
            if (release == null)
                return NotFound();

            var readiness = _readinessService.CheckReadiness(release.ReleaseFolderPath);
            return Ok(readiness);
        }

        [HttpPost("{id:int}/signoff")]
        public async Task<IActionResult> SignOff(int id, [FromBody] ReleaseSignOffRequestDto request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.SignOffStatus))
                return BadRequest("SignOffStatus is required (Approved or Rejected).");

            var status = request.SignOffStatus.Trim();
            if (!status.Equals("Approved", StringComparison.OrdinalIgnoreCase) &&
                !status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
                return BadRequest("SignOffStatus must be 'Approved' or 'Rejected'.");
            request.SignOffStatus = char.ToUpper(status[0]) + status.Substring(1).ToLower();

            var release = await _repo.GetByIdAsync(id);
            if (release == null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(request.SignOffBy))
                request.SignOffBy = User.Identity?.Name ?? "system";

            try
            {
                await _repo.SignOffAsync(id, request);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Sign-off blocked for release {ReleaseId}", id);
                return BadRequest(GetUserMessage(ex, "Release could not be signed off."));
            }

            // Notify Test Managers/Admins that the release was signed off - previously
            // this action sent no email/notification at all.
            var notificationType = request.SignOffStatus.Equals("Approved", StringComparison.OrdinalIgnoreCase)
                ? "ReleaseApproved" : "ReleaseRejected";
            var signOffSubject = $"Release {request.SignOffStatus.ToLower()}: {release.ReleaseName} {release.Version}";
            var signOffFrontendUrl = _configuration["App:FrontendUrl"]?.TrimEnd('/') ?? "";
            var signOffBody = EmailTemplateBuilder.BuildReleaseSignOffEmail(
                release.ReleaseName, release.Version, request.SignOffStatus, request.SignOffBy, request.Comments,
                $"{signOffFrontendUrl}/release-management");
            //await _notificationService.NotifyManagersAndAdminsAsync(id, notificationType, signOffSubject, signOffBody);

            var updated = await _repo.GetByIdAsync(id);
            await PopulateFolderInfoAsync(updated);


            return Ok(updated);
        }

        [HttpGet("{id:int}/signoff-history")]
        public async Task<IActionResult> GetSignOffHistory(int id)
        {
            var history = await _repo.GetSignOffHistoryAsync(id);
            return Ok(history);
        }

        [HttpGet("{id:int}/notifications")]
        public async Task<IActionResult> GetNotifications(int id)
        {
            var notifications = await _repo.GetNotificationsAsync(id);
            return Ok(notifications);
        }

        // ---- helpers ----

        // Cheap, non-reflective folder scan for list/detail display badges, plus the real
        // total-discoverable-test-case count (reflection-based, but cached after the first
        // scan per file via NUnitEngineHelper.Explore()'s last-write-time cache).
        private async Task PopulateFolderInfoAsync(ReleaseModel release)
        {
            if (release == null) return;
            var count = _readinessService.GetDllFileCount(release.ReleaseFolderPath);
            release.DllFileCount = count;
            release.FolderReady = count > 0;

            if (string.IsNullOrWhiteSpace(release.ReleaseFolderPath))
            {
                release.TotalDiscoveredTests = 0;
                return;
            }

            try
            {
                release.TotalDiscoveredTests =
                    await _testSuitesRepository.GetTotalTestCaseCountAsync(release.ReleaseFolderPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to compute total discoverable test count for Release {ReleaseId}", release.ReleaseId);
                release.TotalDiscoveredTests = 0;
            }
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

using Automation.Execution.Worker.Models;

namespace Automation.Execution.Worker.Interfaces
{
    public interface IReleaseRepository
    {
        Task<int> CreateAsync(ReleaseRequestDto releaseRequest);
        Task SetFolderPathAsync(int releaseId, string releaseFolderPath);
        Task DeleteAsync(int releaseId, string modifiedBy);
        Task UpdateAsync(ReleaseRequestDto releaseRequest);
        Task<IEnumerable<ReleaseModel>> GetAllAsync();
        Task<ReleaseModel> GetByIdAsync(int releaseId);
        Task ActivateAsync(int releaseId, string activatedBy);
        Task SignOffAsync(int releaseId, ReleaseSignOffRequestDto request);
        Task<IEnumerable<ReleaseSignOffModel>> GetSignOffHistoryAsync(int releaseId);

        // Notifications
        Task<int> AddNotificationAsync(int releaseId, string notificationType, int? recipientUserId, string recipientEmail, string message);
        Task<IEnumerable<ReleaseNotificationModel>> GetNotificationsAsync(int releaseId);
        Task MarkNotificationAsync(int releaseNotificationId, string status); 

        Task AddTestSuiteAsync(
            int releaseId,
            int testSuiteId,
            string addedBy);

        Task AddTestCaseAsync(
            int releaseId,
            int testCaseId,
            string addedBy);

        Task AddTestSuitesAsync(
            int releaseId,
            List<int> testSuiteIds,
            string addedBy);

        Task AddTestCasesAsync(
            int releaseId,
            List<int> testCaseIds,
            string addedBy);

        Task SyncReleaseTestSuitesAsync(
            int releaseId,
            List<int> testSuiteIds,
            string modifiedBy);

        Task SyncReleaseTestCasesAsync(
            int releaseId,
            List<int> testCaseIds,
            string modifiedBy);

        Task ToggleStatusAsync(
            int releaseId,
            string modifiedBy);
    }
}

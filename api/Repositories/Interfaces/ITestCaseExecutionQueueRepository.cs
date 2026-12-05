using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ITestCaseExecutionQueueRepository
    {
        Task<(int Id, Guid QueueId)> SingleRunNowAsync(int assignmentId, int assignmentTestCaseId, string browser, int? loginUserId = null);

        Task<bool> BulkRunNowAsync(int assignmentId, List<int> assignmentTestCaseIds, string browser, int? loginUserId = null);
        Task<(int Id, Guid QueueId)> SingleScheduleAsync(int assignmentId, int assignmentTestCaseId, DateTime scheduleDate, string browser, int? loginUserId = null);

        Task<bool> BulkScheduleAsync(int assignmentId, List<int> assignmentTestCaseIds, DateTime scheduleDate, string browser, int? loginUserId = null);
        Task<IEnumerable<PendingExecutionQueue>> GetPendingExecutionQueuesAsync();
        Task<int> UpdateQueueStatusAsync(Guid queueId, string status);

        Task<IEnumerable<ReleaseDropdownModel>> GetAssignedReleasesForUserAsync(Guid userId);

        Task<IEnumerable<AssignmentDropdownModel>> GetAssignmentsForUserAsync(Guid userId, int releaseId);

        Task<ReleaseExecutionSummaryModel> GetReleaseExecutionSummaryAsync(int releaseId, Guid userId);

        Task<IEnumerable<AssignedTestCaseModel>> GetReleaseTestCasesAsync(int releaseId, Guid userId);

        Task<IEnumerable<ExecutionEnvironmentModel>> GetMyEnvironmentsAsync(Guid userId);

        Task<IEnumerable<MyReleaseModel>> GetReleasesByEnvironmentAsync(int environmentId, Guid userId);

        Task<TestCaseExecutionHistoryPageDto?> GetExecutionHistoryPageAsync(
            int testCaseAssignmentId,
            Guid userId,
            bool canViewAll
        );

        Task<TestCaseExecutionDetailsDto?> GetExecutionHistoryDetailsAsync(
            int executionId,
            Guid userId,
            bool canViewAll
        );

        Task<ExecutionHistoryScreenshotContentDto?> GetExecutionHistoryScreenshotContentAsync(
            int executionScreenshotId,
            Guid userId,
            bool canViewAll
        );

    }
}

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

        Task<IEnumerable<ReleaseDropdownModel>> GetAssignedReleasesForUserAsync(Guid userId, bool canViewAll);

        Task<IEnumerable<AssignmentDropdownModel>> GetAssignmentsForUserAsync(Guid userId, int releaseId);

        Task<ReleaseExecutionSummaryModel> GetReleaseExecutionSummaryAsync(int releaseId, Guid userId);

        Task<PagedResult<AssignedTestCaseModel>> GetReleaseTestCasesAsync(
            int releaseId,
            Guid userId,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection);

        Task<IEnumerable<ExecutionEnvironmentModel>> GetMyEnvironmentsAsync(Guid userId, bool canViewAll);

        Task<IEnumerable<MyReleaseModel>> GetReleasesByEnvironmentAsync(int environmentId, Guid userId, bool canViewAll);

        Task<TestCaseExecutionHistoryPageDto?> GetExecutionHistoryPageAsync(
            int testCaseAssignmentId,
            Guid userId,
            bool canViewAll
        );

        Task<TestCaseExecutionDetailsDto?> GetExecutionHistoryDetailsAsync(
            int executionId,
            Guid userId,
            bool canViewAll,
            int? executionTestCaseId = null);

        Task<ExecutionHistoryScreenshotContentDto?> GetExecutionHistoryScreenshotContentAsync(
            int executionScreenshotId,
            Guid userId,
            bool canViewAll
        );

        Task<PagedResult<ReleaseExecutionGridModel>> GetReleaseExecutionGridAsync(
            int environmentId,
            Guid userId,
            bool canViewAll,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection);

        Task<ReleaseExecutionInfoModel?> GetReleaseForExecutionAsync(
            int releaseId,
            Guid userId,
            bool canViewAll);

        Task<ExecutionHistoryByTypePageDto?> GetExecutionHistoryByTypeAsync(
            int executionTypeId,
            int entityId,
            Guid userId,
            bool canViewAll,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection,
            string? status,
            string? browser,
            string dateRange,
            string? searchText);

        Task<PagedResult<TestSuiteExecutionGridModel>> GetTestSuiteExecutionGridAsync(
            int environmentId,
            Guid userId,
            bool canViewAll,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection);

        Task<TestSuiteExecutionInfoModel?> GetTestSuiteForExecutionAsync(
            int testSuiteId,
            int releaseId,
            Guid userId,
            bool canViewAll);

        Task<ExecutionDashboardStatsModel> GetExecutionDashboardStatsAsync(
            int environmentId,
            int executionTypeId,
            Guid userId,
            bool canViewAll);

        Task<ExecutionHistoryDetailsDto?> GetExecutionHistoryDetailsByTypeAsync(
            int executionId,
            Guid userId,
            bool canViewAll);

    }
}

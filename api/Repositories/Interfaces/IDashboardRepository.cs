using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IDashboardRepository
    {
        Task<IEnumerable<DashboardRelease>>
            GetReleasesAsync();

        Task<DashboardSummary> GetSummaryAsync(int releaseId, int environmentId);

        Task<DashboardExecutionOverview> GetExecutionOverviewAsync(int releaseId, int environmentId);

        Task<IEnumerable<DashboardTrend>> GetExecutionTrendAsync(int releaseId, int environmentId);

        Task<DashboardExecutionDetails> GetExecutionDetailsAsync(int releaseId, int environmentId);

        Task<IEnumerable<DashboardResult>> GetResultsAsync(int releaseId, int environmentId);

        Task<IEnumerable<DashboardExecutionLog>> GetExecutionLogsAsync(int releaseId, int environmentId);

        Task<IEnumerable<DashboardEnvironment>>
            GetEnvironmentsAsync();

        Task<IEnumerable<DashboardRelease>>
            GetReleasesByEnvironmentAsync(
                int environmentId);
    }
}

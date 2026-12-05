using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ITestCaseExecutionLogRepository
    {
        Task<long> AddAsync(
            TestCaseExecutionLog log);

        Task<IEnumerable<TestCaseExecutionLog>>
            GetByTestCaseAssignmentAsync(
                int executionId,
                int testCaseAssignmentId);

        Task<IEnumerable<TestCaseExecutionLog>>
            GetByExecutionAsync(
                int executionId);

        Task<IEnumerable<ReleaseExecutionLogDto>>
            GetByReleaseAsync(
                int releaseId);
    }
}
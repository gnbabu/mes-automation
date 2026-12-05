using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ITestSuiteRepository
    {
        Task<IEnumerable<TestSuiteModel>> GetAllAsync();

        Task<TestSuiteModel?> GetByIdAsync(int testSuiteId);

        Task<int> CreateAsync(
            string testSuiteName,
            string version,
            string releaseNotes,
            Guid createdBy,
            int documentId);

        Task ApproveAsync(
            int testSuiteId,
            Guid approvedBy);

        Task RejectAsync(
            int testSuiteId,
            Guid rejectedBy);
        Task DeleteAsync(
            int testSuiteId);

        Task UpdateReleaseNotesAsync(
            int testSuiteId,
            string releaseNotes);

        Task<IEnumerable<TestCaseTypeModel>> GetStatusesAsync();
    }
}
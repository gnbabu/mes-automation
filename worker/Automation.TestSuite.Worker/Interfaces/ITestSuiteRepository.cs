using Automation.TestSuite.Worker.Models;

namespace Automation.TestSuite.Worker.Interfaces
{
    public interface ITestSuiteRepository
    {

        Task UpdateStatusAsync(
            int testSuiteId,
            string status);

        Task UpdateEntryAssembly(
            int testSuiteId,
            string assemblyName);

        Task MarkExtractedAsync(
            int testSuiteId);

        Task MarkActivatedAsync(
            int testSuiteId, string activeLocation);

        Task MarkFailedAsync(
            int testSuiteId,
            string status);

        Task UpdateActiveFolderPathAsync(
            int testSuiteId,
            string activeFolderPath);

        Task UpdateArchiveFolderPathAsync(
            int testSuiteId,
            string archiveFolderPath);

        Task InsertTestCaseAsync(
            int testSuiteId,
            TestCaseManifest testCase);

        Task<TestSuiteModel?> GetByIdAsync(
            int testSuiteId);

        Task<int> CreateAsync(
            string testSuiteName,
            string version,
            string releaseNotes,
            Guid createdBy,
            int documentId);

        Task<bool> ExistsAsync(
            string testSuiteName,
            string version);
    }
}

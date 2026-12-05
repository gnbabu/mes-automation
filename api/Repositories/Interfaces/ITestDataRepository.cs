using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ITestDataRepository
    {
        Task<IEnumerable<TestDataTestCase>> GetMyTestCasesAsync(Guid userId, int environmentId);
        Task<IEnumerable<TestDataTestCaseV2>> GetMyTestCasesAsyncV2(Guid userId, int environmentId);
        Task<TestDataAssignmentV2?> ResolveAssignmentAsyncV2(int assignmentTestCaseId);
        Task<TestDataAssignment?> ResolveAssignmentAsync(int assignmentTestCaseId);
        Task<IEnumerable<AutomationDataSection>> UpsertModelSectionsAsync(string flowName, IEnumerable<string> sectionNames);
        Task<TestDataDocumentRecord?> GetDocumentAsync(string libraryName, string className, string methodName, Guid? userId, int environmentId);
        Task<TestDataSaveResult> SaveDocumentAsync(string libraryName, string className, string methodName,
            Guid userId, int environmentId, string flowName, string dataJson, long? expectedVersion);
        Task<IEnumerable<TestDataCopySource>> GetCopySourcesAsync(string libraryName, string className, string methodName,
            string flowName, Guid userId, int environmentId);

        Task<TestDataDocumentRecord?> GetDocumentAsyncV2(
            int testCaseId,
            int releaseId,
            Guid userId,
            int environmentId);

        Task<TestDataSaveResult> SaveDocumentAsyncV2(
            int testCaseId,
            int releaseId,
            Guid userId,
            int environmentId,
            string dataJson,
            long? expectedVersion);

        Task<IEnumerable<TestDataCopySourceV2>> GetCopySourcesAsyncV2(
            int testCaseId,
            int releaseId,
            int environmentId,
            Guid userId);
    }
}

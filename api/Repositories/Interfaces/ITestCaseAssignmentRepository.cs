using AutomationAPI.Repositories.Models;
using AutomationPortal.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ITestCaseAssignmentRepository
    {

        //New Assignment Implementation
        Task<IEnumerable<TestCaseAssignmentEntity>> GetAssignmentsByUserIdAsync(Guid userId);

        Task<IEnumerable<AssignedTestCase>> GetTestCasesByAssignmentNameAndUserAsync(string assignmentName, Guid assignedUserId);

        Task<string?> GetReleaseLifecycleForAssignmentAsync(int assignmentId);
        Task<IEnumerable<AssignedTestCase>> GetAllAssignedTestCasesForReleaseAsync(int releaseId);
        Task<int> CreateOrUpdateAssignmentWithTestCasesAsync(AssignmentCreateUpdateRequest request);

        Task<bool> UpdateAssignedTestCaseStatusAsync(AssignedTestCaseStatusUpdate request);

        Task<IEnumerable<ReleaseModel>>
            GetReleasesByEnvironmentAsync(
                int environmentId);

        Task<IEnumerable<EnvironmentModel>>
             GetEnvironmentsAsync();

        Task<IEnumerable<TestSuiteAssignmentModel>>
            GetTestSuitesByReleaseAsync(
                int releaseId);

        Task<IEnumerable<TestCaseAssignmentModel>>
            GetTestCasesByTestSuiteAsync(
                int testSuiteId);

        Task<IEnumerable<CurrentAssignmentModel>>
            GetAssignmentsByReleaseAsync(
                int releaseId,
                bool includeInactive);

        Task<IEnumerable<UserAssignmentModel>>
            GetUsersAsync();

        Task<int> UnassignTestCaseAsync(
            int testCaseAssignmentId,
            Guid modifiedBy);

        Task<IEnumerable<TestCaseAssignmentHistoryModel>>
            GetAssignmentHistoryByEnvironmentAndReleaseAsync(
                int environmentId,
                int releaseId);

        Task<IEnumerable<TestCaseAssignmentHistoryModel>>
            GetAssignmentHistoryByAssignmentIdAsync(
                int testCaseAssignmentId);

        Task<int?> GetEnvironmentIdForAssignmentAsync(
            int testCaseAssignmentId
        );

        Task<IEnumerable<TestCaseAssignmentModel>> GetReleaseTestCasesByTestSuiteAsync(
            int releaseId,
            int testSuiteId);
    }
}

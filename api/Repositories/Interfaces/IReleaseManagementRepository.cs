using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IReleaseManagementRepository
    {
        //
        // RELEASES
        //

        Task<IEnumerable<ReleaseModel>>
            GetReleasesAsync();

        Task<ReleaseModel?>
            GetReleaseByIdAsync(
                int releaseId);

        Task<int> CreateReleaseAsync(
            ReleaseRequest request);

        Task UpdateReleaseAsync(
            int releaseId,
            ReleaseRequest request);

        //
        // ENVIRONMENTS
        //

        Task<IEnumerable<EnvironmentModel>>
            GetEnvironmentsAsync();

        //
        // AVAILABLE TEST SUITES
        //

        Task<IEnumerable<TestSuiteModel>>
            GetTestSuitesAsync();

        //
        // AVAILABLE TEST CASES
        //

        Task<IEnumerable<TestCaseModelNew>>
            GetTestCasesAsync();

        Task<IEnumerable<TestCaseModelNew>>
            GetTestCasesByTestSuiteAsync(
                int testSuiteId);

        //
        // TEST CASE TYPES
        //

        Task<IEnumerable<TestCaseTypeModel>>
            GetTestCaseTypesAsync();

        //
        // RELEASE TEST SUITES
        //

        Task<IEnumerable<TestSuiteModel>>
            GetReleaseTestSuitesAsync(
                int releaseId);

        Task AddTestSuiteAsync(
            int releaseId,
            int testSuiteId,
            Guid addedBy);

        Task RemoveTestSuiteAsync(
            int releaseId,
            int testSuiteId);

        //
        // RELEASE TEST CASES
        //

        Task<IEnumerable<TestCaseModelNew>>
            GetReleaseTestCasesAsync(
                int releaseId);

        Task AddTestCaseAsync(
            int releaseId,
            int testCaseId,
            Guid addedBy);

        Task RemoveTestCaseAsync(
            int releaseId,
            int testCaseId);

        //
        // BULK OPERATIONS
        //

        Task AddTestSuitesAsync(
            int releaseId,
            IEnumerable<int> testSuiteIds,
            Guid addedBy);

        Task AddTestCasesAsync(
            int releaseId,
            IEnumerable<int> testCaseIds,
            Guid addedBy);

        //
        // RELEASE SUMMARY
        //

        Task<int> GetTestSuiteCountAsync(
            int releaseId);

        Task<int> GetTestCaseCountAsync(
            int releaseId);

        Task<int> GetEstimatedDurationSecondsAsync(
            int releaseId);

        //
        // RELEASE STATUS
        //

        Task ToggleStatusAsync(
            int releaseId,
            bool IsActive,
            Guid modifiedBy);

        //
        // DELETE RELEASE
        //

        Task DeleteReleaseAsync(
            int releaseId,
            Guid modifiedBy);

        Task ActivateReleaseAsync(
            int releaseId,
            Guid activatedBy);
    }
}
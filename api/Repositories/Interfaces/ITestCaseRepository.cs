using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ITestCaseRepository
    {
        Task<IEnumerable<TestCaseModelNew>>
            GetAllAsync();

        Task<IEnumerable<TestCaseModelNew>>
            GetByTestSuiteAsync(
                int testSuiteId);

        Task<TestCaseModelNew?>
            GetByIdAsync(
                string testCaseId);
    }
}
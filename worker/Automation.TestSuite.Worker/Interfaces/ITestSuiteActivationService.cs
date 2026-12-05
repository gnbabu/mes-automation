using Automation.TestSuite.Worker.Models;

namespace Automation.TestSuite.Worker.Services.Interfaces
{
    public interface ITestSuiteActivationService
    {
        Task<string> ActivateAsync(
            TestSuiteModel testSuite,
            string extractionFolder,
            CancellationToken cancellationToken);

    }
}

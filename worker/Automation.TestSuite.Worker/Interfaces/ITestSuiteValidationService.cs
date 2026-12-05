using Automation.TestSuite.Worker.Models;

namespace Automation.TestSuite.Worker.Services.Interfaces
{
    public interface ITestSuiteValidationService
    {
        Task ValidateAsync(
            TestSuiteModel testSuite,
            string extractionFolder,
            CancellationToken cancellationToken);
    }
}

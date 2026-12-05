using Automation.TestSuite.Worker.Models;

namespace Automation.TestSuite.Worker.Interfaces
{
    public interface ITestSuiteExtractionService
    {
        Task<string> ExtractAsync(
            TestSuiteModel testSuite,
            string zipFilePath,
            CancellationToken cancellationToken);
    }
}

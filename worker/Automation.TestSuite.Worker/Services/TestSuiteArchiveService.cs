using Automation.TestSuite.Worker.Interfaces;
using Automation.TestSuite.Worker.Models;
using Automation.TestSuite.Worker.Services.Interfaces;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Automation.TestSuite.Worker.Services
{
    public class TestSuiteArchiveService
        : ITestSuiteArchiveService
    {
        private readonly TestSuiteSettings _settings;
        private readonly ILogger<TestSuiteArchiveService> _logger;

        public TestSuiteArchiveService(
            IOptions<TestSuiteSettings> options,
            ILogger<TestSuiteArchiveService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public async Task<string> ArchiveAsync(
            TestSuiteModel testSuite,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation(
                    "Beginning archive for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                if (!File.Exists(testSuite.IncomingLocationPath))
                {
                    throw new FileNotFoundException(
                        $"TestSuite package not found: {testSuite.IncomingLocationPath}");
                }

                var archiveFolder =
                    Path.Combine(
                        _settings.ArchivePath,
                        testSuite.TestSuiteName,
                        testSuite.Version);

                _logger.LogInformation(
                    "Archive folder: {Folder}",
                    archiveFolder);

                Directory.CreateDirectory(
                    archiveFolder);

                var archiveFile =
                    Path.Combine(
                        archiveFolder,
                        Path.GetFileName(
                            testSuite.IncomingLocationPath));

                _logger.LogInformation(
                    "Archiving file to: {File}",
                    archiveFile);

                File.Copy(
                    testSuite.IncomingLocationPath,
                    archiveFile,
                    true);

                if (!File.Exists(archiveFile))
                {
                    throw new InvalidOperationException(
                        $"Archive file was not created: {archiveFile}");
                }

                _logger.LogInformation(
                    "Archive completed. Removing original file: {SourceFile}",
                    testSuite.IncomingLocationPath);

                File.Delete(
                    testSuite.IncomingLocationPath);

                _logger.LogInformation(
                    "Original file removed successfully.");

                _logger.LogInformation(
                    "TestSuiteId {TestSuiteId} archived successfully.",
                    testSuite.TestSuiteId);

                return archiveFolder;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to archive TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                throw;
            }
        }
    }
}

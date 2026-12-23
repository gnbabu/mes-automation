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

        public Task<string> ArchiveAsync(
            TestSuiteModel testSuite,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation(
                    "Beginning archive for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                cancellationToken.ThrowIfCancellationRequested();

                //
                // VALIDATE SOURCE FILE
                //
                var incomingPath = testSuite.IncomingLocationPath;

                if (!File.Exists(incomingPath))
                {
                    throw new FileNotFoundException(
                        $"TestSuite package not found: {incomingPath}");
                }

                //
                // BUILD ARCHIVE PATH WITH TESTSUITE ID
                //
                var archiveFolder = Path.Combine(
                    _settings.ArchivePath,
                    testSuite.TestSuiteName,
                    testSuite.Version,
                    testSuite.TestSuiteId.ToString());

                _logger.LogInformation(
                    "Archive folder: {Folder}",
                    archiveFolder);

                Directory.CreateDirectory(archiveFolder);

                //
                // DESTINATION FILE
                //
                var archiveFile = Path.Combine(
                    archiveFolder,
                    Path.GetFileName(incomingPath));

                _logger.LogInformation(
                    "Archiving file to: {File}",
                    archiveFile);

                cancellationToken.ThrowIfCancellationRequested();

                //
                // COPY FILE TO ARCHIVE
                //
                File.Copy(
                    incomingPath,
                    archiveFile,
                    true);

                if (!File.Exists(archiveFile))
                {
                    throw new InvalidOperationException(
                        $"Archive file was not created: {archiveFile}");
                }

                //
                // REMOVE ORIGINAL FILE
                //
                _logger.LogInformation(
                    "Archive completed. Removing original file: {SourceFile}",
                    incomingPath);

                File.Delete(incomingPath);

                _logger.LogInformation(
                    "Original file removed successfully.");

                _logger.LogInformation(
                    "TestSuiteId {TestSuiteId} archived successfully.",
                    testSuite.TestSuiteId);

                return Task.FromResult(archiveFolder);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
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

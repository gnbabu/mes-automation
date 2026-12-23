using Automation.TestSuite.Worker.Exceptions;
using Automation.TestSuite.Worker.Interfaces;
using Automation.TestSuite.Worker.Models;
using Automation.TestSuite.Worker.Repositories;
using Automation.TestSuite.Worker.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Automation.TestSuite.Worker.Services
{
    public class TestSuiteActivationService
        : ITestSuiteActivationService
    {
        private readonly TestSuiteSettings _settings;
        private readonly ILogger<TestSuiteActivationService> _logger;
        private readonly ITestSuiteRepository _testSuiteRepository;

        public TestSuiteActivationService(
            IOptions<TestSuiteSettings> options,
            ILogger<TestSuiteActivationService> logger,
            ITestSuiteRepository testSuiteRepository)
        {
            _settings = options.Value;
            _logger = logger;
            _testSuiteRepository = testSuiteRepository;
        }

        public async Task<string> ActivateAsync(
            TestSuiteModel testSuite,
            string extractionFolder,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation(
                    "Beginning activation for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                cancellationToken.ThrowIfCancellationRequested();

                //
                // VALIDATE EXTRACTION FOLDER
                //
                if (!Directory.Exists(extractionFolder))
                {
                    throw new ActivationFailedException(
                        $"Extraction folder not found: {extractionFolder}");
                }

                //
                // VALIDATE AND READ MANIFEST
                //
                var manifestPath = Path.Combine(
                    extractionFolder,
                    "testsuite-manifest.json");

                if (!File.Exists(manifestPath))
                {
                    throw new ActivationFailedException(
                        "testsuite-manifest.json not found.");
                }

                var manifestJson = await File.ReadAllTextAsync(
                    manifestPath,
                    cancellationToken);

                var manifest = JsonSerializer.Deserialize<TestSuiteManifest>(
                    manifestJson,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                if (manifest == null)
                {
                    throw new ActivationFailedException(
                        "Unable to deserialize manifest.");
                }

                //
                // BUILD ACTIVATION PATH WITH TESTSUITE ID
                //
                var activeFolder = Path.Combine(
                    _settings.ActivePath,
                    testSuite.TestSuiteName,
                    testSuite.Version,
                    testSuite.TestSuiteId.ToString());

                _logger.LogInformation(
                    "Target Activation Folder: {Folder}",
                    activeFolder);

                //
                // REMOVE EXISTING ACTIVATION FOLDER
                //
                if (Directory.Exists(activeFolder))
                {
                    _logger.LogInformation(
                        "Removing existing activation folder: {Folder}",
                        activeFolder);

                    Directory.Delete(
                        activeFolder,
                        true);
                }

                //
                // CREATE ACTIVATION FOLDER
                //
                _logger.LogInformation(
                    "Creating activation folder: {Folder}",
                    activeFolder);

                Directory.CreateDirectory(activeFolder);

                //
                // COPY EXTRACTED FILES
                //
                _logger.LogInformation(
                    "Copying files from extraction folder to active folder.");

                CopyDirectory(
                    extractionFolder,
                    activeFolder);

                cancellationToken.ThrowIfCancellationRequested();

                var activatedFiles = Directory.GetFiles(
                    activeFolder,
                    "*",
                    SearchOption.AllDirectories);

                _logger.LogInformation(
                    "Activation completed. Copied {FileCount} file(s).",
                    activatedFiles.Length);

                //
                // UPDATE ENTRY ASSEMBLY
                //
                await _testSuiteRepository.UpdateEntryAssembly(
                    testSuite.TestSuiteId,
                    manifest.EntryAssembly);

                //
                // REGISTER TEST CASES
                //
                foreach (var testCase in manifest.TestCases)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await _testSuiteRepository.InsertTestCaseAsync(
                        testSuite.TestSuiteId,
                        testCase);
                }

                _logger.LogInformation(
                    "TestSuiteId {TestSuiteId} activated successfully at {ActiveFolder}",
                    testSuite.TestSuiteId,
                    activeFolder);

                return activeFolder;
            }
            catch (ActivationFailedException)
            {
                throw;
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
                    "Activation failed for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                throw new ActivationFailedException(
                    $"Activation failed for TestSuiteId {testSuite.TestSuiteId}",
                    ex);
            }
        }

        private static void CopyDirectory(
            string sourceFolder,
            string destinationFolder)
        {
            Directory.CreateDirectory(destinationFolder);

            foreach (var file in Directory.GetFiles(sourceFolder))
            {
                var destinationFile = Path.Combine(
                    destinationFolder,
                    Path.GetFileName(file));

                File.Copy(
                    file,
                    destinationFile,
                    true);
            }

            foreach (var directory in Directory.GetDirectories(sourceFolder))
            {
                var destinationDirectory = Path.Combine(
                    destinationFolder,
                    Path.GetFileName(directory));

                CopyDirectory(
                    directory,
                    destinationDirectory);
            }
        }
    }
}
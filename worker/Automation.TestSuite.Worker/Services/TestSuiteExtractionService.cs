using Automation.TestSuite.Worker.Exceptions;
using Automation.TestSuite.Worker.Interfaces;
using Automation.TestSuite.Worker.Models;
using Automation.TestSuite.Worker.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.IO.Compression;

namespace Automation.TestSuite.Worker.Services
{
    public class TestSuiteExtractionService
        : ITestSuiteExtractionService
    {
        private readonly TestSuiteSettings _settings;
        private readonly ILogger<TestSuiteExtractionService> _logger;

        public TestSuiteExtractionService(
            IOptions<TestSuiteSettings> options,
            ILogger<TestSuiteExtractionService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public async Task<string> ExtractAsync(
            TestSuiteModel testSuite,
            string zipFilePath,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation(
                    "Beginning extraction for TestSuiteId {TestSuiteId}.",
                    testSuite.TestSuiteId);

                _logger.LogInformation(
                    "TestSuite Name: {TestSuiteName}, Version: {Version}",
                    testSuite.TestSuiteName,
                    testSuite.Version);

                _logger.LogInformation(
                    "Source Zip: {ZipFilePath}",
                    zipFilePath);

                if (!File.Exists(zipFilePath))
                {
                    throw new ExtractionFailedException(
                        $"TestSuite package not found: {zipFilePath}");
                }

                cancellationToken.ThrowIfCancellationRequested();

                //
                // EXTRACTION FOLDER WITH TESTSUITE ID
                //
                var extractionFolder = Path.Combine(
                    _settings.ExtractionPath,
                    testSuite.TestSuiteName,
                    testSuite.Version,
                    testSuite.TestSuiteId.ToString());

                _logger.LogInformation(
                    "Target Extraction Folder: {Folder}",
                    extractionFolder);

                //
                // REMOVE EXISTING EXTRACTION FOLDER
                //
                if (Directory.Exists(extractionFolder))
                {
                    _logger.LogInformation(
                        "Removing existing extraction folder: {Folder}",
                        extractionFolder);

                    Directory.Delete(
                        extractionFolder,
                        true);
                }

                //
                // CREATE EXTRACTION FOLDER
                //
                Directory.CreateDirectory(extractionFolder);

                //
                // EXTRACT ZIP
                //
                _logger.LogInformation(
                    "Extracting zip file {ZipFilePath}",
                    zipFilePath);

                ZipFile.ExtractToDirectory(
                    zipFilePath,
                    extractionFolder,
                    overwriteFiles: true);

                cancellationToken.ThrowIfCancellationRequested();

                //
                // VERIFY EXTRACTED FILES
                //
                var extractedFiles = Directory.GetFiles(
                    extractionFolder,
                    "*",
                    SearchOption.AllDirectories);

                _logger.LogInformation(
                    "Extraction completed. Extracted {FileCount} file(s).",
                    extractedFiles.Length);

                foreach (var file in extractedFiles)
                {
                    _logger.LogDebug(
                        "Extracted File: {File}",
                        file);
                }

                _logger.LogInformation(
                    "TestSuiteId {TestSuiteId} extracted successfully to {Folder}",
                    testSuite.TestSuiteId,
                    extractionFolder);

                return extractionFolder;
            }
            catch (ExtractionFailedException)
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
                    "Extraction failed for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                throw new ExtractionFailedException(
                    $"Failed to extract TestSuiteId {testSuite.TestSuiteId}",
                    ex);
            }
        }
    }
}
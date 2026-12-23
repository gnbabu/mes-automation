using Automation.TestSuite.Worker.Exceptions;
using Automation.TestSuite.Worker.Models;
using Automation.TestSuite.Worker.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Text.Json;

namespace Automation.TestSuite.Worker.Services
{
    public class TestSuiteValidationService
        : ITestSuiteValidationService
    {
        private readonly ILogger<TestSuiteValidationService> _logger;

        public TestSuiteValidationService(
            ILogger<TestSuiteValidationService> logger)
        {
            _logger = logger;
        }

        public async Task ValidateAsync(
            TestSuiteModel testSuite,
            string extractionFolder,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation(
                    "Beginning validation for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                if (!Directory.Exists(extractionFolder))
                {
                    throw new ValidationFailedException(
                        $"Extraction folder not found: {extractionFolder}");
                }

                //
                // MANIFEST VALIDATION
                //
                var manifestPath = Path.Combine(
                    extractionFolder,
                    "testsuite-manifest.json");

                if (!File.Exists(manifestPath))
                {
                    throw new ValidationFailedException(
                        "testsuite-manifest.json not found.");
                }

                _logger.LogInformation(
                    "Manifest located: {ManifestPath}",
                    manifestPath);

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
                    throw new ValidationFailedException(
                        "Manifest could not be parsed.");
                }

                if (string.IsNullOrWhiteSpace(manifest.TestSuiteName))
                {
                    throw new ValidationFailedException(
                        "Manifest TestSuiteName is required.");
                }

                if (string.IsNullOrWhiteSpace(manifest.Version))
                {
                    throw new ValidationFailedException(
                        "Manifest Version is required.");
                }

                if (string.IsNullOrWhiteSpace(manifest.EntryAssembly))
                {
                    throw new ValidationFailedException(
                        "Manifest EntryAssembly is required.");
                }

                if (string.IsNullOrWhiteSpace(manifest.EntryType))
                {
                    throw new ValidationFailedException(
                        "Manifest EntryType is required.");
                }

                _logger.LogInformation(
                    "Manifest loaded successfully.");

                _logger.LogInformation(
                    "Manifest TestSuiteName: {TestSuiteName}",
                    manifest.TestSuiteName);

                _logger.LogInformation(
                    "Manifest Version: {Version}",
                    manifest.Version);

                _logger.LogInformation(
                    "Manifest EntryAssembly: {EntryAssembly}",
                    manifest.EntryAssembly);

                //
                // ENTRY ASSEMBLY VALIDATION
                //
                var entryAssemblyPath = Path.Combine(
                    extractionFolder,
                    manifest.EntryAssembly);

                if (!File.Exists(entryAssemblyPath))
                {
                    throw new ValidationFailedException(
                        $"Entry assembly '{manifest.EntryAssembly}' was not found.");
                }

                _logger.LogInformation(
                    "Entry assembly validated: {Assembly}",
                    manifest.EntryAssembly);

                //
                // DLL VALIDATION
                //
                var dllFiles = Directory.GetFiles(
                    extractionFolder,
                    "*.dll",
                    SearchOption.AllDirectories);

                if (dllFiles.Length == 0)
                {
                    throw new ValidationFailedException(
                        $"No DLL files found for TestSuiteId {testSuite.TestSuiteId}");
                }

                _logger.LogInformation(
                    "Found {DllCount} dll file(s) for TestSuiteId {TestSuiteId}",
                    dllFiles.Length,
                    testSuite.TestSuiteId);

                foreach (var dll in dllFiles)
                {
                    _logger.LogInformation(
                        "DLL Found: {DllPath}",
                        dll);
                }

                //
                // ENTRY TYPE VALIDATION - METADATA ONLY
                //
                var runtimeDirectory =
                    Path.GetDirectoryName(typeof(object).Assembly.Location);

                if (string.IsNullOrWhiteSpace(runtimeDirectory))
                {
                    throw new ValidationFailedException(
                        "Unable to determine .NET runtime assembly directory.");
                }

                var runtimeAssemblies = Directory.GetFiles(
                    runtimeDirectory,
                    "*.dll");

                var resolverPaths = runtimeAssemblies
                    .Concat(dllFiles)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                var resolver = new PathAssemblyResolver(
                    resolverPaths);

                using var metadataContext =
                    new MetadataLoadContext(resolver);

                var assembly = metadataContext.LoadFromAssemblyPath(
                    entryAssemblyPath);

                var entryTypes = assembly
                    .GetTypes()
                    .Where(t =>
                        string.Equals(
                            t.Namespace,
                            manifest.EntryType,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (entryTypes.Count == 0)
                {
                    var availableTypes = string.Join(
                        ", ",
                        assembly.GetTypes()
                            .Select(t => t.FullName));

                    throw new ValidationFailedException(
                        $"No types were found in namespace '{manifest.EntryType}'. " +
                        $"Available types: {availableTypes}");
                }

                _logger.LogInformation(
                    "Entry namespace validated: {EntryType}. Found {TypeCount} type(s).",
                    manifest.EntryType,
                    entryTypes.Count);

                //
                // VALIDATION SUCCESS
                //
                _logger.LogInformation(
                    "Validation completed successfully for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);
            }
            catch (ValidationFailedException)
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
                    "Validation failed for TestSuiteId {TestSuiteId}",
                    testSuite.TestSuiteId);

                throw new ValidationFailedException(
                    $"Validation failed for TestSuiteId {testSuite.TestSuiteId}",
                    ex);
            }
        }
    }
}
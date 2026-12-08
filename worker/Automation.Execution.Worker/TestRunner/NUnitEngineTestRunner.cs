using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Microsoft.Extensions.Options;
using NUnit; // EnginePackageSettings
using NUnit.Engine;
using System.Xml;

namespace Automation.Execution.Worker.TestRunner
{
    // Replaces ReflectionTestRunner. Runs tests through NUnit's real execution engine
    // (already referenced as a package, previously unused) instead of hand-rolled
    // reflection, so async test methods, [OneTimeSetUp]/[OneTimeTearDown],
    // TestContext.Parameters/CurrentContext, [Ignore]/[Explicit], and attribute-generated
    // parameterized tests ([Values]/[Range]/[Combinatorial]/[TestFixtureSource]) all work
    // correctly - they're handled by NUnit itself, not approximated by us.
    //
    // Runs each package in an isolated child process (ProcessModel=Separate) by default,
    // so one hung/crashed Selenium test can't freeze TestQueueWorker's shared queue for
    // every user/Release. Falls back to in-process execution only if the isolated process
    // can't load NUnit.Framework at all - which happens when the Release folder has just
    // the bare test DLL rather than a full publish output (.deps.json + dependencies)
    // alongside it. for why this fallback exists and what's required for
    // isolated execution to actually take effect in production.
    public class NUnitEngineTestRunner : Automation.Execution.Worker.Interfaces.ITestRunner
    {
        private readonly ILogger<NUnitEngineTestRunner> _logger;

        private readonly TestRuntimeSettings _runtimeSettings;

        public NUnitEngineTestRunner(
            ILogger<NUnitEngineTestRunner> logger,
            IOptions<TestRuntimeSettings> runtimeSettings)
        {
            _logger =
                logger;

            _runtimeSettings =
                runtimeSettings.Value;
        }

        public Task<List<TestExecutionResult>> RunAsync(TestRunRequest request)
        {
            return Task.Run(() => RunCore(request));
        }

        private string CreateExecutionDirectory()
        {
            if (
                string.IsNullOrWhiteSpace(
                    _runtimeSettings.ExecutionWorkingPath)
            )
            {
                throw new InvalidOperationException(
                    "TestRuntime:ExecutionWorkingPath is not configured.");
            }

            /*
             * Deployment can create the parent folder,
             * but this also makes local development safe.
             */
            Directory.CreateDirectory(
                _runtimeSettings.ExecutionWorkingPath);

            /*
             * Each NUnit execution gets its own isolated folder.
             *
             * Using a GUID avoids collisions when parallel
             * executions are enabled.
             */
            var executionDirectory =
                Path.Combine(
                    _runtimeSettings.ExecutionWorkingPath,
                    Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(
                executionDirectory);

            _logger.LogInformation(
                "Created TestRunner execution directory {ExecutionDirectory}",
                executionDirectory);

            return executionDirectory;
        }

        private static void CopyDirectory(
            string sourceDirectory,
            string destinationDirectory,
            bool overwrite)
        {
            if (!Directory.Exists(sourceDirectory))
            {
                throw new DirectoryNotFoundException(
                    $"Source directory was not found: " +
                    $"{sourceDirectory}");
            }

            Directory.CreateDirectory(
                destinationDirectory);

            /*
             * Copy files in the current directory.
             */
            foreach (
                var sourceFile in
                Directory.EnumerateFiles(
                    sourceDirectory,
                    "*",
                    SearchOption.TopDirectoryOnly)
            )
            {
                var fileName =
                    Path.GetFileName(
                        sourceFile);

                var destinationFile =
                    Path.Combine(
                        destinationDirectory,
                        fileName);

                File.Copy(
                    sourceFile,
                    destinationFile,
                    overwrite);
            }

            /*
             * Recursively preserve subdirectories,
             * including TestFiles.
             */
            foreach (
                var sourceSubdirectory in
                Directory.EnumerateDirectories(
                    sourceDirectory)
            )
            {
                var directoryName =
                    Path.GetFileName(
                        sourceSubdirectory);

                var destinationSubdirectory =
                    Path.Combine(
                        destinationDirectory,
                        directoryName);

                CopyDirectory(
                    sourceSubdirectory,
                    destinationSubdirectory,
                    overwrite);
            }
        }

        private string PrepareExecutionDirectory(
            TestRunRequest request)
        {
            if (
                string.IsNullOrWhiteSpace(
                    _runtimeSettings.SharedRuntimePath) ||
                !Directory.Exists(
                    _runtimeSettings.SharedRuntimePath)
            )
            {
                throw new DirectoryNotFoundException(
                    $"Shared TestRuntime directory was not found: " +
                    $"{_runtimeSettings.SharedRuntimePath}");
            }

            if (
                string.IsNullOrWhiteSpace(
                    request.LibsPath) ||
                !Directory.Exists(
                    request.LibsPath)
            )
            {
                throw new DirectoryNotFoundException(
                    $"TestSuite directory was not found: " +
                    $"{request.LibsPath}");
            }

            var executionDirectory =
                CreateExecutionDirectory();

            /*
             * 1. Copy the shared platform runtime first.
             */
            CopyDirectory(
                _runtimeSettings.SharedRuntimePath,
                executionDirectory,
                overwrite: true);

            /*
             * 2. Copy TestSuite second.
             *
             * Anything shipped specifically with this TestSuite
             * overrides the shared runtime version.
             */
            CopyDirectory(
                request.LibsPath,
                executionDirectory,
                overwrite: true);

            /*
             * Preserve the TestSuite-specific configuration.
             *
             * TestRuntime also contains appSettings.json, but the
             * TestSuite's deployed configuration should win.
             */
            CopyFileIfExists(
                Path.Combine(
                    request.LibsPath,
                    "appSettings.json"),
                Path.Combine(
                    executionDirectory,
                    "appSettings.json"));

            CopyFileIfExists(
                Path.Combine(
                    request.LibsPath,
                    "testsuite-manifest.json"),
                Path.Combine(
                    executionDirectory,
                    "testsuite-manifest.json"));

            /*
             * The clean TestRuntime intentionally does not deploy
             * System.Text.Json.dll. Remove an old private copy that
             * may still exist in a previously packaged TestSuite.
             *
             * The isolated net8.0 process will use the .NET 8
             * shared-framework assembly.
             */
            var privateSystemTextJson =
                Path.Combine(
                    executionDirectory,
                    "System.Text.Json.dll");

            if (File.Exists(privateSystemTextJson))
            {
                File.Delete(
                    privateSystemTextJson);

                _logger.LogInformation(
                    "Removed private System.Text.Json.dll from " +
                    "execution directory {ExecutionDirectory}.",
                    executionDirectory);
            }

            _logger.LogInformation(
                "Prepared TestRunner execution directory. " +
                "RuntimePath={RuntimePath}, " +
                "TestSuitePath={TestSuitePath}, " +
                "ExecutionDirectory={ExecutionDirectory}",
                _runtimeSettings.SharedRuntimePath,
                request.LibsPath,
                executionDirectory);

            return executionDirectory;
        }

        private static void CopyFileIfExists(
            string sourceFile,
            string destinationFile)
        {
            if (!File.Exists(sourceFile))
            {
                return;
            }

            File.Copy(
                sourceFile,
                destinationFile,
                overwrite: true);
        }

        private void DeleteExecutionDirectory(string? executionDirectory)
        {
            if (string.IsNullOrWhiteSpace(
                executionDirectory))
            {
                return;
            }

            try
            {
                if (Directory.Exists(
                    executionDirectory))
                {
                    Directory.Delete(
                        executionDirectory,
                        recursive: true);

                    _logger.LogInformation(
                        "Deleted TestRunner execution directory " +
                        "{ExecutionDirectory}",
                        executionDirectory);
                }
            }
            catch (Exception ex)
            {
                /*
                 * Cleanup failure must never replace the
                 * actual NUnit execution result.
                 *
                 * A child process or WebDriver may briefly
                 * retain a file handle during shutdown.
                 */
                _logger.LogWarning(
                    ex,
                    "Unable to delete TestRunner execution " +
                    "directory {ExecutionDirectory}.",
                    executionDirectory);
            }
        }

        private List<TestExecutionResult> RunCore(
            TestRunRequest request)
        {
            string? executionDirectory =
                null;

            try
            {
                /*
                 * Combine:
                 *
                 * 1. TestSuite-specific files
                 * 2. Centrally managed Selenium runtime
                 *
                 * NUnit executes from this isolated directory.
                 */
                executionDirectory =
                    PrepareExecutionDirectory(
                        request);

                var dllPath =
                    ResolveDllPath(
                        executionDirectory,
                        request.Library);

                if (dllPath == null)
                {
                    return new List<TestExecutionResult>
                    {
                        Failure(
                            "AssemblyResolve",
                            request.ClassName ?? string.Empty,
                            $"Could not find test assembly " +
                            $"'{request.Library}' in " +
                            $"'{executionDirectory}'.")
                    };
                }

                _logger.LogInformation(
                    "Resolved TestSuite assembly. " +
                    "Library={Library}, " +
                    "DllPath={DllPath}",
                    request.Library,
                    dllPath);

                XmlNode exploreResult;

                try
                {
                    exploreResult =
                        NUnitEngineHelper.Explore(
                            dllPath);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to explore {Dll}",
                        dllPath);

                    return new List<TestExecutionResult>
                    {
                        Failure(
                            "AssemblyLoad",
                            request.Library ?? string.Empty,
                            ex.Message)
                    };
                }

                TestFilter filter;

                if (
                    string.IsNullOrEmpty(
                        request.ClassName)
                    &&
                    string.IsNullOrEmpty(
                        request.MethodName)
                )
                {
                    filter =
                        TestFilter.Empty;
                }
                else
                {
                    filter =
                        NUnitEngineHelper.BuildFilter(
                            exploreResult,
                            request.ClassName,
                            request.MethodName);

                    if (filter == null)
                    {
                        return new List<TestExecutionResult>
                {
                    Failure(
                        request.MethodName ?? string.Empty,
                        request.ClassName ?? string.Empty,
                        $"No test matching " +
                        $"Class='{request.ClassName}', " +
                        $"Method='{request.MethodName}' " +
                        $"was found in " +
                        $"'{Path.GetFileName(dllPath)}'.")
                };
                    }
                }

                XmlNode runResult;

                bool wasIsolated;

                try
                {
                    runResult =
                        RunPackage(
                            dllPath,
                            request,
                            filter,
                            isolated: true);

                    wasIsolated =
                        true;

                    if (
                        NUnitEngineHelper
                            .IsUnrunnableResult(
                                runResult)
                    )
                    {
                        _logger.LogWarning(
                            "Isolated execution of {Dll} returned " +
                            "NotRunnable/Invalid. Falling back to " +
                            "in-process execution for this run.",
                            dllPath);

                        runResult =
                            RunPackage(
                                dllPath,
                                request,
                                filter,
                                isolated: false);

                        wasIsolated =
                            false;
                    }
                }
                catch (NUnitEngineException ex)
                    when (
                        NUnitEngineHelper
                            .IsMissingFrameworkDependency(
                                ex)
                    )
                {
                    _logger.LogWarning(
                        ex,
                        "Isolated execution of {Dll} failed because " +
                        "a required dependency could not be loaded. " +
                        "Falling back to in-process execution.",
                        dllPath);

                    runResult =
                        RunPackage(
                            dllPath,
                            request,
                            filter,
                            isolated: false);

                    wasIsolated =
                        false;
                }

                LogFailureStackTraces(
                    runResult);

                return ParseRunResults(
                    runResult,
                    wasIsolated);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed preparing or executing TestSuite. " +
                    "Library={Library}, " +
                    "LibsPath={LibsPath}, " +
                    "ExecutionDirectory={ExecutionDirectory}",
                    request.Library,
                    request.LibsPath,
                    executionDirectory);

                return new List<TestExecutionResult>
        {
            Failure(
                "TestRuntime",
                request.ClassName ?? string.Empty,
                ex.Message)
        };
            }
            finally
            {
                DeleteExecutionDirectory(
                    executionDirectory);
            }
        }

        private void LogFailureStackTraces(XmlNode runResult)
        {
            foreach (XmlNode failure in runResult.SelectNodes("//*[failure/stack-trace]")!)
            {
                var stackTrace = failure.SelectSingleNode("failure/stack-trace")?.InnerText;
                if (string.IsNullOrWhiteSpace(stackTrace)) continue;
                _logger.LogWarning("Test failure in {Name}: {Message}\n{StackTrace}",
                    failure.Attributes?["fullname"]?.Value ?? failure.Attributes?["name"]?.Value,
                    failure.SelectSingleNode("failure/message")?.InnerText?.Trim(),
                    stackTrace.Trim());
            }
        }

        private XmlNode RunPackage(string dllPath, TestRunRequest request, TestFilter filter, bool isolated)
        {
            var package = new TestPackage(dllPath);
            package.AddSetting(EnginePackageSettings.ProcessModel, isolated ? "Separate" : "InProcess");

            // Tells the engine where this package's tests are "based" - harmless and
            // generally correct to set, but confirmed by direct testing this does NOT
            // change the spawned agent process's real OS-level working directory (it
            // stayed AutomationAPI's own directory regardless). That turned out to
            // matter: Selenium.BaseComponents.Utilities.SettingsReader used to read
            // "appSettings.json" relative to Directory.GetCurrentDirectory(), which
            // picked up AutomationAPI's own appsettings.json instead (matched case-
            // insensitively on Windows) - no "AppSettings:AutomationAPI" key there,
            // producing a null apiUrl and "must be an absolute URI" HttpClient failures.
            // The actual fix was in SettingsReader itself (resolve relative to its own
            // assembly location instead of CWD) - kept this setting anyway since it's
            // still correct/useful for whatever the engine itself uses it for.
            // project relying on a relative-path config file, not just this one.
            var workDirectory = Path.GetDirectoryName(dllPath);
            if (!string.IsNullOrEmpty(workDirectory))
                package.AddSetting(EnginePackageSettings.WorkDirectory, workDirectory);

            var testParameters = new Dictionary<string, string>();

            testParameters["UseLoginAliases"] = request.UseLoginAliases.ToString();

            if (!string.IsNullOrWhiteSpace(request.Browser))
            {
                testParameters["Browser"] =
                    request.Browser;
            }

            if (!string.IsNullOrWhiteSpace(request.AccessToken))
            {
                testParameters["AccessToken"] =
                    request.AccessToken;
            }

            if (request.ExecutionId > 0)
            {
                testParameters["ExecutionId"] =
                    request.ExecutionId.ToString();
            }

            if (request.TestCaseAssignmentId > 0)
            {
                testParameters["TestCaseAssignmentId"] =
                    request.TestCaseAssignmentId.ToString();
            }

            if (request.EnvironmentId.HasValue)
            {
                testParameters["EnvironmentId"] =
                    request.EnvironmentId.Value.ToString();
            }


            if (testParameters.Count > 0)
            {
                // Set both the modern dictionary form and the legacy string form, so the
                // parameters are readable via TestContext.Parameters regardless of which
                // NUnit.Framework version the test project was built against (the console
                // runner does the same for exactly this reason).
                package.AddSetting("TestParametersDictionary", testParameters);
                package.AddSetting("TestParameters", string.Join(";", testParameters.Select(kv => $"{kv.Key}={kv.Value}")));
            }

            // `filter` was built by name (class+method), not by NUnit's numeric test-case
            // `id` - confirmed by direct testing that ids are only valid within the exact
            // TestPackage/runner instance that produced them, so a name-based filter is
            // required here to be safely reusable against this brand-new package/runner.
            using var runner = NUnitEngineHelper.Engine.GetRunner(package);
            return runner.Run(listener: null, filter: filter);
        }

        private static string? ResolveDllPath(
            string libsPath,
            string? library)
        {
            if (!Directory.Exists(libsPath))
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(library))
            {
                return null;
            }

            var expectedLibraryName =
                Path.GetFileNameWithoutExtension(
                    library);

            return Directory
                .GetFiles(
                    libsPath,
                    "*.dll",
                    SearchOption.TopDirectoryOnly)
                .FirstOrDefault(
                    dllPath =>
                        Path.GetFileNameWithoutExtension(
                            dllPath)
                        .Equals(
                            expectedLibraryName,
                            StringComparison.OrdinalIgnoreCase));
        }

        private static List<TestExecutionResult> ParseRunResults(XmlNode runResult, bool wasIsolated)
        {
            var results = new List<TestExecutionResult>();

            foreach (XmlNode testCase in runResult.SelectNodes("//test-case")!)
            {
                var name = testCase.Attributes?["methodname"]?.Value ?? testCase.Attributes?["name"]?.Value ?? "";
                var className = testCase.Attributes?["classname"]?.Value ?? "";
                var resultAttr = testCase.Attributes?["result"]?.Value ?? "Inconclusive";

                var outcome = resultAttr switch
                {
                    "Passed" => TestOutcome.Passed,
                    "Failed" => TestOutcome.Failed,
                    "Skipped" => TestOutcome.Skipped,
                    "Warning" => TestOutcome.Skipped,
                    _ => TestOutcome.Inconclusive
                };

                string message = "";
                var failureNode = testCase.SelectSingleNode("failure/message");
                var reasonNode = testCase.SelectSingleNode("reason/message");
                if (failureNode != null)
                    message = failureNode.InnerText;
                else if (reasonNode != null)
                    message = reasonNode.InnerText;

                // Surfaces TestContext.WriteLine output (e.g. APIGatway's
                // "GetEnvironmentDetails failed: ..."/"GetLoginUserCredentials failed:
                // ..." diagnostics on a best-effort API call failure) into the stored
                // ErrorMessage - previously invisible anywhere once the isolated child
                // process exited, making failures like a silent API-resolution fallback
                // impossible to diagnose from the Portal/DB alone.
                var outputNode = testCase.SelectSingleNode("output");
                if (outputNode != null && !string.IsNullOrWhiteSpace(outputNode.InnerText))
                    message = string.IsNullOrEmpty(message)
                        ? outputNode.InnerText
                        : $"{message}\n--- Test output ---\n{outputNode.InnerText}";

                DateTime? startTime = ParseXmlDateTime(testCase.Attributes?["start-time"]?.Value);
                DateTime? endTime = ParseXmlDateTime(testCase.Attributes?["end-time"]?.Value);

                results.Add(new TestExecutionResult
                {
                    Name = name,
                    ClassName = className,
                    Outcome = outcome,
                    Message = message,
                    StartTime = startTime,
                    EndTime = endTime,
                    WasIsolated = wasIsolated
                });
            }

            return results;
        }

        private static DateTime? ParseXmlDateTime(string? value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            return DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt)
                ? dt
                : null;
        }

        private static TestExecutionResult Failure(string name, string className, string message) => new()
        {
            Name = name,
            ClassName = className,
            Outcome = TestOutcome.Failed,
            Message = message,
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow
        };
    }
}

using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Text.Json;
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

        public Task<List<TestExecutionResult>> RunAsync(
            TestRunRequest request,
            CancellationToken cancellationToken = default)
        {
            return RunCoreAsync(
                request,
                cancellationToken);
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

            try
            {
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
                 * 3. Preserve TestSuite-specific configuration.
                 *
                 * The TestSuite configuration takes precedence
                 * over the shared runtime configuration.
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
                 * 4. Remove private System.Text.Json.dll.
                 *
                 * The isolated .NET 8 process uses the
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
                        "Removed private System.Text.Json.dll " +
                        "from execution directory {ExecutionDirectory}.",
                        executionDirectory);
                }

                /*
                 * 5. Directory preparation completed successfully.
                 */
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
            catch (Exception ex)
            {
                /*
                 * If any copy or preparation operation fails,
                 * clean up the partially created GUID directory.
                 *
                 * Preserve the original exception so the
                 * Execution Worker can report the actual failure.
                 */
                _logger.LogError(
                    ex,
                    "Failed preparing TestRunner execution directory. " +
                    "ExecutionDirectory={ExecutionDirectory}, " +
                    "RuntimePath={RuntimePath}, " +
                    "TestSuitePath={TestSuitePath}",
                    executionDirectory,
                    _runtimeSettings.SharedRuntimePath,
                    request.LibsPath);

                DeleteExecutionDirectory(
                    executionDirectory);

                throw;
            }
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

        private async Task<List<TestExecutionResult>> RunCoreAsync(
            TestRunRequest request,
            CancellationToken cancellationToken)
        {
            string? executionDirectory = null;

            try
            {
                /*
                 * 1. Prepare execution directory.
                 */
                cancellationToken.ThrowIfCancellationRequested();

                executionDirectory =
                    PrepareExecutionDirectory(request);

                cancellationToken.ThrowIfCancellationRequested();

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
                    "Library={Library}, DllPath={DllPath}",
                    request.Library,
                    dllPath);

                /*
                 * 2. Prepare child-process request.
                 */
                var requestFilePath =
                    Path.Combine(
                        executionDirectory,
                        "nunit-request.json");

                var resultFilePath =
                    Path.Combine(
                        executionDirectory,
                        "nunit-result.xml");

                var childRequest =
                    new NUnitChildRequest
                    {
                        DllPath = dllPath,
                        ResultFilePath = resultFilePath,
                        ClassName = request.ClassName,
                        MethodName = request.MethodName,
                        Browser = request.Browser,
                        EnvironmentId = request.EnvironmentId,

                        ExecutionId = request.ExecutionId,
                        ExecutionTestCaseId = request.ExecutionTestCaseId,
                        TestCaseAssignmentId = request.TestCaseAssignmentId,
                        WorkflowLeaseToken = request.WorkflowLeaseToken,

                        UseLoginAliases = request.UseLoginAliases,
                        AccessToken = request.AccessToken
                    };

                var json =
                    JsonSerializer.Serialize(childRequest);

                await File.WriteAllTextAsync(
                    requestFilePath,
                    json,
                    cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                /*
                 * 3. Launch the same Worker executable
                 *    in NUnit child-process mode.
                 */
                var executablePath =
                    Environment.ProcessPath;

                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    throw new InvalidOperationException(
                        "Unable to resolve Execution Worker executable path.");
                }

                var startInfo =
                    new ProcessStartInfo
                    {
                        FileName = executablePath,
                        WorkingDirectory = executionDirectory,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };

                startInfo.ArgumentList.Add(
                    "--nunit-child");

                startInfo.ArgumentList.Add(
                    requestFilePath);

                _logger.LogInformation(
                    "Starting NUnit child process. " +
                    "ExecutionId={ExecutionId}, " +
                    "ExecutionDirectory={ExecutionDirectory}",
                    request.ExecutionId,
                    executionDirectory);

                using var process =
                    new Process
                    {
                        StartInfo = startInfo
                    };

                var processStarted = false;

                try
                {
                    /*
                     * 4. Start child process.
                     */
                    cancellationToken.ThrowIfCancellationRequested();

                    if (!process.Start())
                    {
                        throw new InvalidOperationException(
                            "Unable to start NUnit child process.");
                    }

                    processStarted = true;

                    _logger.LogInformation(
                        "NUnit child process started. " +
                        "ExecutionId={ExecutionId}, " +
                        "ProcessId={ProcessId}",
                        request.ExecutionId,
                        process.Id);

                    /*
                     * 5. Read stdout and stderr concurrently
                     *    to prevent redirected pipe deadlocks.
                     */
                    var stdoutTask =
                        process.StandardOutput.ReadToEndAsync();

                    var stderrTask =
                        process.StandardError.ReadToEndAsync();

                    /*
                     * 6. Configure execution timeout and
                     *    Windows service cancellation.
                     */
                    var timeoutMinutes =
                        _runtimeSettings.ExecutionTimeoutMinutes > 0
                            ? _runtimeSettings.ExecutionTimeoutMinutes
                            : 60;

                    using var timeoutCts =
                        new CancellationTokenSource(
                            TimeSpan.FromMinutes(timeoutMinutes));

                    using var linkedCts =
                        CancellationTokenSource.CreateLinkedTokenSource(
                            timeoutCts.Token,
                            cancellationToken);

                    try
                    {
                        await process.WaitForExitAsync(
                            linkedCts.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        /*
                         * The process-scoped finally block
                         * handles termination and waiting.
                         *
                         * Distinguish service cancellation
                         * from execution timeout.
                         */
                        if (cancellationToken.IsCancellationRequested)
                        {
                            throw new OperationCanceledException(
                                $"NUnit execution cancelled. " +
                                $"ExecutionId={request.ExecutionId}",
                                cancellationToken);
                        }

                        throw new TimeoutException(
                            $"NUnit execution exceeded " +
                            $"{timeoutMinutes} minutes. " +
                            $"ExecutionId={request.ExecutionId}");
                    }

                    /*
                     * 7. Collect child-process output.
                     */
                    var stdout = await stdoutTask;
                    var stderr = await stderrTask;

                    if (!string.IsNullOrWhiteSpace(stdout))
                    {
                        _logger.LogInformation(
                            "NUnit child output: {Output}",
                            stdout);
                    }

                    if (!string.IsNullOrWhiteSpace(stderr))
                    {
                        _logger.LogWarning(
                            "NUnit child error output: {Output}",
                            stderr);
                    }

                    if (process.ExitCode != 0)
                    {
                        throw new InvalidOperationException(
                            $"NUnit child process failed. " +
                            $"ExitCode={process.ExitCode}. " +
                            $"Error={stderr}");
                    }

                    cancellationToken.ThrowIfCancellationRequested();

                    /*
                     * 8. Validate NUnit result file.
                     */
                    if (!File.Exists(resultFilePath))
                    {
                        throw new FileNotFoundException(
                            "NUnit child process did not generate result XML.",
                            resultFilePath);
                    }

                    /*
                     * 9. Load NUnit XML result.
                     */
                    var resultXml =
                        new XmlDocument
                        {
                            XmlResolver = null
                        };

                    using (var reader = XmlReader.Create(
                        resultFilePath,
                        new XmlReaderSettings
                        {
                            DtdProcessing = DtdProcessing.Prohibit,
                            XmlResolver = null
                        }))
                    {
                        resultXml.Load(reader);
                    }

                    var runResult =
                        resultXml.DocumentElement
                        ?? throw new InvalidOperationException(
                            "NUnit child returned empty result XML.");

                    /*
                     * 10. Handle invalid NUnit execution.
                     */
                    if (NUnitEngineHelper.IsUnrunnableResult(runResult))
                    {
                        return new List<TestExecutionResult>
                        {
                            Failure(
                                "NUnitExecution",
                                request.ClassName ?? string.Empty,
                                "NUnit returned NotRunnable/Invalid. " +
                                runResult.OuterXml)
                        };
                    }

                    /*
                     * 11. Log NUnit failure stack traces.
                     */
                    LogFailureStackTraces(runResult);

                    /*
                     * 12. Parse NUnit execution results.
                     */
                    var results =
                        ParseRunResults(
                            runResult,
                            wasIsolated: true);

                    if (results.Count == 0)
                    {
                        return new List<TestExecutionResult>
                {
                    Failure(
                        "NUnitExecution",
                        request.ClassName ?? string.Empty,
                        "NUnit completed without returning " +
                        "any test-case results.")
                };
                    }

                    return results;
                }
                finally
                {
                    /*
                     * 13. Guarantee child-process termination
                     *     before execution-directory cleanup.
                     *
                     * This runs on success, failure,
                     * timeout, and cancellation.
                     */
                    if (processStarted)
                    {
                        try
                        {
                            if (!process.HasExited)
                            {
                                _logger.LogWarning(
                                    "Terminating NUnit child process. " +
                                    "ExecutionId={ExecutionId}, " +
                                    "ProcessId={ProcessId}",
                                    request.ExecutionId,
                                    process.Id);

                                try
                                {
                                    process.Kill(
                                        entireProcessTree: true);
                                }
                                catch (InvalidOperationException)
                                {
                                    // Process already exited.
                                }

                                await process.WaitForExitAsync(
                                    CancellationToken.None);
                            }
                        }
                        catch (Exception cleanupEx)
                        {
                            /*
                             * Do not replace the original
                             * execution exception.
                             */
                            _logger.LogWarning(
                                cleanupEx,
                                "Unable to confirm NUnit child " +
                                "process termination. " +
                                "ExecutionId={ExecutionId}",
                                request.ExecutionId);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInformation(
                    "NUnit execution cancelled. " +
                    "ExecutionId={ExecutionId}",
                    request.ExecutionId);

                throw;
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
                /*
                 * 14. Delete the GUID execution directory
                 *     after child-process handling.
                 */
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

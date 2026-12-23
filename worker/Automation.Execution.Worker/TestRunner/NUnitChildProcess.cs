using Automation.Execution.Worker.Models;
using NUnit;
using NUnit.Engine;
using System.Text.Json;
using System.Xml;

namespace Automation.Execution.Worker.TestRunner
{
    public static class NUnitChildProcess
    {
        public static async Task<int> RunAsync(
            string requestFilePath)
        {
            try
            {
                if (!File.Exists(requestFilePath))
                {
                    Console.Error.WriteLine(
                        $"NUnit request file not found: {requestFilePath}");

                    return 1;
                }

                var json = await File.ReadAllTextAsync(
                    requestFilePath);

                var request =
                    JsonSerializer.Deserialize<NUnitChildRequest>(
                        json);

                if (request == null)
                {
                    Console.Error.WriteLine(
                        "Unable to deserialize NUnit child request.");

                    return 1;
                }

                if (string.IsNullOrWhiteSpace(request.DllPath) ||
                    !File.Exists(request.DllPath))
                {
                    Console.Error.WriteLine(
                        $"Test assembly not found: {request.DllPath}");

                    return 1;
                }

                if (string.IsNullOrWhiteSpace(request.ResultFilePath))
                {
                    Console.Error.WriteLine(
                        "NUnit result file path is required.");

                    return 1;
                }

                var resultDirectory =
                    Path.GetDirectoryName(request.ResultFilePath);

                if (!string.IsNullOrWhiteSpace(resultDirectory))
                {
                    Directory.CreateDirectory(resultDirectory);
                }

                var package = new TestPackage(
                    request.DllPath);

                package.AddSetting(
                    EnginePackageSettings.ProcessModel,
                    "InProcess");

                var workDirectory =
                    Path.GetDirectoryName(request.DllPath);

                if (!string.IsNullOrWhiteSpace(workDirectory))
                {
                    package.AddSetting(
                        EnginePackageSettings.WorkDirectory,
                        workDirectory);
                }

                //
                // NUnit execution parameters
                //
                var parameters =
                    new Dictionary<string, string>();

                parameters["UseLoginAliases"] =
                    request.UseLoginAliases.ToString();

                if (!string.IsNullOrWhiteSpace(request.Browser))
                {
                    parameters["Browser"] =
                        request.Browser;
                }

                if (!string.IsNullOrWhiteSpace(request.AccessToken))
                {
                    parameters["AccessToken"] =
                        request.AccessToken;
                }

                if (request.ExecutionId > 0)
                {
                    parameters["ExecutionId"] =
                        request.ExecutionId.ToString();
                }

                if (request.TestCaseAssignmentId > 0)
                {
                    parameters["TestCaseAssignmentId"] =
                        request.TestCaseAssignmentId.ToString();
                }

                if (request.ExecutionTestCaseId.HasValue)
                {
                    parameters["ExecutionTestCaseId"] =
                        request.ExecutionTestCaseId.Value.ToString();
                }

                if (request.WorkflowLeaseToken.HasValue)
                {
                    parameters["WorkflowLeaseToken"] =
                        request.WorkflowLeaseToken.Value.ToString("D");
                }

                if (request.EnvironmentId.HasValue)
                {
                    parameters["EnvironmentId"] =
                        request.EnvironmentId.Value.ToString();
                }

                package.AddSetting(
                    "TestParametersDictionary",
                    parameters);

                package.AddSetting(
                    "TestParameters",
                    string.Join(
                        ";",
                        parameters.Select(
                            p => $"{p.Key}={p.Value}")));

                //
                // Build NUnit filter
                //
                var filter = BuildFilter(
                    request.ClassName,
                    request.MethodName);

                //
                // Execute NUnit
                //
                using var engine =
                    TestEngineActivator.CreateInstance();

                using var runner =
                    engine.GetRunner(package);

                XmlNode result =
                    runner.Run(
                        listener: null,
                        filter: filter);

                //
                // Persist NUnit XML
                //
                await File.WriteAllTextAsync(
                    request.ResultFilePath,
                    result.OuterXml);

                Console.WriteLine(
                    "NUnit child execution completed.");

                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(
                    ex.ToString());

                return 1;
            }
        }

        private static TestFilter BuildFilter(
            string? className,
            string? methodName)
        {
            if (string.IsNullOrWhiteSpace(className) &&
                string.IsNullOrWhiteSpace(methodName))
            {
                return TestFilter.Empty;
            }

            var clauses =
                new List<string>();

            if (!string.IsNullOrWhiteSpace(className))
            {
                clauses.Add(
                    $"<class>{System.Security.SecurityElement.Escape(className)}</class>");
            }

            if (!string.IsNullOrWhiteSpace(methodName))
            {
                clauses.Add(
                    $"<method>{System.Security.SecurityElement.Escape(methodName)}</method>");
            }

            var filterXml =
                "<filter><and>" +
                string.Join("", clauses) +
                "</and></filter>";

            return new TestFilter(filterXml);
        }
    }

    public sealed class NUnitChildRequest
    {
        public string DllPath { get; set; } =
            string.Empty;

        public string ResultFilePath { get; set; } =
            string.Empty;

        public string? ClassName { get; set; }

        public string? MethodName { get; set; }

        public string? Browser { get; set; }

        public int? EnvironmentId { get; set; }

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public bool UseLoginAliases { get; set; }

        public string? AccessToken { get; set; }
        public int? ExecutionTestCaseId { get; set; }

        public Guid? WorkflowLeaseToken { get; set; }
    }
}
using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using System.Net;
using System.Text;

namespace Automation.Notification.Worker.Services
{
    public sealed class WorkflowReportRenderer
        : IWorkflowReportRenderer
    {
        public Dictionary<string, string> RenderHtml(
            WorkflowExecutionReportData data)
        {
            ArgumentNullException.ThrowIfNull(data);

            var root = data.Executions
                .FirstOrDefault(x =>
                    x.ParentExecutionId == null &&
                    x.ExecutionTypeName == "Release");

            if (root == null)
            {
                throw new InvalidOperationException(
                    "Workflow report requires a root Release execution.");
            }

            var testCases = data.Executions
                .Where(x => x.ExecutionTypeName == "TestCase")
                .OrderBy(x => x.ExecutionId)
                .ToList();

            var passed = testCases.Count(x =>
                x.ExecutionStatusName == "Completed");

            var failed = testCases.Count(x =>
                x.ExecutionStatusName == "Failed");

            var cancelled = testCases.Count(x =>
                x.ExecutionStatusName == "Cancelled");

            var summary = new StringBuilder();

            summary.AppendLine("<table border='1' cellpadding='6' cellspacing='0'>");
            summary.AppendLine($"<tr><td>Total Test Cases</td><td>{testCases.Count}</td></tr>");
            summary.AppendLine($"<tr><td>Completed</td><td>{passed}</td></tr>");
            summary.AppendLine($"<tr><td>Failed</td><td>{failed}</td></tr>");
            summary.AppendLine($"<tr><td>Cancelled</td><td>{cancelled}</td></tr>");
            summary.AppendLine("</table>");

            var results = new StringBuilder();

            results.AppendLine("<table border='1' cellpadding='6' cellspacing='0'>");
            results.AppendLine("<tr><th>Test Case</th><th>Execution ID</th><th>Status</th><th>Duration</th><th>Error</th></tr>");

            foreach (var testCase in testCases)
            {
                var result = data.Results
                    .FirstOrDefault(x =>
                        x.ExecutionId == testCase.ExecutionId);

                results.AppendLine("<tr>");
                results.AppendLine($"<td>{Encode(testCase.ExecutionName)}</td>");
                results.AppendLine($"<td>{testCase.ExecutionId}</td>");
                results.AppendLine($"<td>{Encode(testCase.ExecutionStatusName)}</td>");
                results.AppendLine($"<td>{result?.DurationSeconds?.ToString("0.##") ?? "N/A"}</td>");
                results.AppendLine($"<td>{Encode(result?.ErrorMessage)}</td>");
                results.AppendLine("</tr>");
            }

            results.AppendLine("</table>");

            var logs = new StringBuilder();

            if (data.Logs.Count > 0)
            {
                logs.AppendLine("<table border='1' cellpadding='6' cellspacing='0'>");
                logs.AppendLine("<tr><th>Step</th><th>Level</th><th>Message</th></tr>");

                foreach (var log in data.Logs)
                {
                    logs.AppendLine("<tr>");
                    logs.AppendLine($"<td>{Encode(log.StepName)}</td>");
                    logs.AppendLine($"<td>{Encode(log.LogLevel)}</td>");
                    logs.AppendLine($"<td>{Encode(log.LogMessage)}</td>");
                    logs.AppendLine("</tr>");
                }

                logs.AppendLine("</table>");
            }
            else
            {
                logs.AppendLine("<p>No execution logs included.</p>");
            }

            return new Dictionary<string, string>
            {
                ["ReleaseName"] =
                    root.ExecutionName ?? root.EntityId.ToString(),

                ["ExecutionId"] =
                    root.ExecutionId.ToString(),

                ["ExecutionStatus"] =
                    root.ExecutionStatusName,

                ["CompletedDateTime"] =
                    root.CompletedDateTime?.ToString(
                        "yyyy-MM-dd HH:mm:ss") ?? "N/A",

                ["ExecutionSummary"] =
                    summary.ToString(),

                ["TestCaseResults"] =
                    results.ToString(),

                ["ExecutionLogs"] =
                    logs.ToString(),

                ["EnvironmentName"] =
                    "N/A"
            };
        }

        private static string Encode(string? value)
        {
            return WebUtility.HtmlEncode(
                value ?? string.Empty);
        }
    }
}
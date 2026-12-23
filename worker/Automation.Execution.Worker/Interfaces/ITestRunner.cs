
using Automation.Execution.Worker.TestRunner;

namespace Automation.Execution.Worker.Interfaces
{
    public class TestRunRequest
    {
        public string LibsPath { get; set; } = "";
        public string? Library { get; set; }
        public string? ClassName { get; set; }
        public string? MethodName { get; set; }
        public string? Browser { get; set; }
        public string? AccessToken { get; set; }
        public int ExecutionId { get; set; }
        public int TestCaseAssignmentId { get; set; }
        public int? LoginUserId { get; set; }
        public int? EnvironmentId { get; set; }

        public bool UseLoginAliases { get; set; } = false;
        public int? ExecutionTestCaseId { get; set; }
        public Guid? WorkflowLeaseToken { get; set; }
    }

    public interface ITestRunner
    {
        Task<List<TestExecutionResult>> RunAsync(TestRunRequest request,
            CancellationToken cancellationToken = default);
    }
}

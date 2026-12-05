namespace AutomationAPI.Repositories.TestRunner
{
    public class TestRunRequest
    {
        public string LibsPath { get; set; } =
            string.Empty;

        public string? Library { get; set; }

        public string? ClassName { get; set; }

        public string? MethodName { get; set; }

        public string? Browser { get; set; }

        public string? AccessToken { get; set; }

        public int ExecutionId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int? EnvironmentId { get; set; }
    }

    public interface ITestRunner
    {
        Task<List<TestExecutionResult>> RunAsync(TestRunRequest request);
    }
}

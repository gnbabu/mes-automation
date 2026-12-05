namespace AutomationAPI.Repositories.Models
{
    public class AssignedTestCaseModel
    {
        public int TestCaseAssignmentId { get; set; }

        public int? TestCaseId { get; set; }

        public string? MethodName { get; set; }

        public string? TestCaseDescription { get; set; }

        public string? Environment { get; set; }

        public string? Priority { get; set; }

        public string? TestCaseStatus { get; set; }

        public bool HasLogs { get; set; }

        public bool HasScreenshots { get; set; }

    }
}

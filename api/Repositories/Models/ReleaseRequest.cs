namespace AutomationAPI.Repositories.Models
{
    public class ReleaseRequest
    {
        public int? ReleaseId { get; set; }

        public string ReleaseName { get; set; } =
            string.Empty;

        public string Version { get; set; } =
            string.Empty;

        public int? EnvironmentId { get; set; }

        public string? Description { get; set; }

        public List<int> TestSuiteIds { get; set; } =
            new();

        public List<int> TestCaseIds { get; set; } =
            new();

        public string HeaderColorStart { get; set; } =
            "#5c3c9e";

        public string HeaderColorEnd { get; set; } =
            "#7c4dff";

        public Guid CreatedBy { get; set; }

        public Guid ModifiedBy { get; set; }

        public ReleaseWorkflowDto? Workflow { get; set; }
    }
}

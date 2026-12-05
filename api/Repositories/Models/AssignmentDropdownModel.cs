namespace AutomationAPI.Repositories.Models
{
    public class AssignmentDropdownModel
    {
        public int AssignmentId { get; set; }

        public string AssignmentName { get; set; } = string.Empty;

        public int ReleaseId { get; set; }

        public string ReleaseName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public string ReleaseLifecycle { get; set; } = string.Empty;

        public int? EnvironmentId { get; set; }

        public string Environment { get; set; } = string.Empty;

        public int AssignedUserId { get; set; }
    }
}

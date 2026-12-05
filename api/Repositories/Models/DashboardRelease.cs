namespace AutomationAPI.Repositories.Models
{
    public class DashboardRelease
    {
        public int ReleaseId { get; set; }

        public string? ReleaseName { get; set; }

        public string? Version { get; set; }

        public string? ReleaseLifecycle { get; set; }
    }
}

namespace AutomationAPI.Repositories.Models
{
    public class DashboardResponse
    {
        public DashboardSummary Summary { get; set; } =
            new();

        public DashboardOverview Overview { get; set; } =
            new();

        public List<DashboardTrend> Trend { get; set; } =
            new();

        public List<DashboardResult> Results { get; set; } =
            new();
    }
}

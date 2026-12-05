namespace AutomationAPI.Repositories.Models
{
    public class RecurringScheduleFilterOptionsModel
    {
        public List<DropdownOptionModel> ExecutionTypes { get; set; } = [];
        public List<DropdownOptionModel> ReleaseOptions { get; set; } = [];
        public List<DropdownOptionModel> TestSuiteOptions { get; set; } = [];
        public List<DropdownOptionModel> EnvironmentOptions { get; set; } = [];
    }
}

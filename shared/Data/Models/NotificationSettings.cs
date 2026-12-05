namespace Shared.Data.Models
{
    public class NotificationSettings
    {
        public int PollingIntervalSeconds { get; set; }

        public string TemplateFolder { get; set; }
            = string.Empty;

        public string GenericAutomationEmail { get; set; }
            = string.Empty;

        public NotificationRetrySettings Retry { get; set; }
            = new();
    }
}

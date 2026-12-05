namespace Shared.Data.Models
{
    public class NotificationRetrySettings
    {
        public bool Enabled { get; set; }

        public int MaxRetryCount { get; set; }

        public int RetryDelaySeconds { get; set; }
    }

}

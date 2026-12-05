namespace Shared.Data.Models
{
    public class EmailNotificationQueueModel
    {
        public int EmailNotificationQueueId { get; set; }

        public int NotificationTypeId { get; set; }

        public int? NotificationSourceTypeId { get; set; }

        public int? SourceId { get; set; }

        public string RecipientEmails { get; set; } = string.Empty;

        public string? Subject { get; set; }

        public string? PayloadJson { get; set; }

        public string? ErrorMessage { get; set; }

        public int RetryCount { get; set; }

        public int EmailNotificationStatusId { get; set; }

        public DateTime CreatedDateTime { get; set; }

        public DateTime? LastAttemptDateTime { get; set; }

        public DateTime? NextRetryDateTime { get; set; }

        public DateTime? ProcessedDateTime { get; set; }
        public string NotificationTypeCode { get; set; }
            = string.Empty;
        public string NotificationSourceTypeCode { get; set; }
            = string.Empty;
    }
}
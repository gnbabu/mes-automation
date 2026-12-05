namespace Shared.Data.Models
{
    public sealed class NotificationRequest
    {
        public string NotificationTypeCode { get; set; }
            = string.Empty;

        public string? NotificationSourceTypeCode { get; set; }

        public int? SourceId { get; set; }

        public string Title { get; set; }
            = string.Empty;

        public string? Message { get; set; }

        public string? LinkUrl { get; set; }

        public object? EmailPayload { get; set; }

        public IEnumerable<string>? RecipientEmails { get; set; }

        public Guid? CreatedBy { get; set; }

        public bool SendEmail { get; set; } = true;

        public bool SendInApp { get; set; } = true;
    }
}
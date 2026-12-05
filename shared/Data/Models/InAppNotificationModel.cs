namespace Shared.Data.Models
{
    public class InAppNotificationModel
    {
        public int InAppNotificationId { get; set; }

        public int NotificationTypeId { get; set; }

        public int? NotificationSourceTypeId { get; set; }

        public int? SourceId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Message { get; set; }

        public string? LinkUrl { get; set; }

        public Guid UserId { get; set; }

        public bool IsRead { get; set; }

        public DateTime? ReadOn { get; set; }

        public DateTime CreatedOn { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? LastModifiedOn { get; set; }

        public Guid? LastModifiedBy { get; set; }

        public bool IsActive { get; set; }

        public string NotificationTypeCode { get; set; }
            = string.Empty;

        public string NotificationSourceTypeCode { get; set; }
            = string.Empty;
    }
}
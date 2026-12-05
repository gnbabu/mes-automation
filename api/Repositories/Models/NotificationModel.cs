namespace AutomationAPI.Repositories.Models
{
    public class NotificationModel
    {
        public int NotificationId { get; set; }

        public Guid? UserId { get; set; }

        public string NotificationType { get; set; }
            = string.Empty;

        public string Title { get; set; }
            = string.Empty;

        public string? Message { get; set; }

        public string? LinkUrl { get; set; }

        public string SourceType { get; set; }
            = string.Empty;

        public int? SourceId { get; set; }

        public bool IsRead { get; set; }

        public DateTime? ReadOn { get; set; }

        public DateTime CreatedOn { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? LastModifiedOn { get; set; }

        public Guid? LastModifiedBy { get; set; }

        public bool IsActive { get; set; }
    }
}

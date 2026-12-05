namespace AutomationAPI.Repositories.Models
{
    public class ActivityLogModel
    {
        public int ActivityLogId { get; set; }

        public string EntityType { get; set; } = string.Empty;

        public int? EntityId { get; set; }

        public string EntityName { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public Guid? UserId { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string? Details { get; set; }

        public DateTime CreatedOn { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? LastModifiedOn { get; set; }

        public Guid? LastModifiedBy { get; set; }
    }

    public class ActivityLogPagedResult
    {
        public IEnumerable<ActivityLogModel> Items { get; set; }
            = Array.Empty<ActivityLogModel>();

        public int TotalCount { get; set; }
    }

    public class ActivityLogFilter
    {
        public string? EntityType { get; set; }

        public int? EntityId { get; set; }

        public Guid? UserId { get; set; }

        public string? Action { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 25;
    }

    public class ActivityFieldChange
    {
        public string Field { get; set; } = string.Empty;

        public object? Old { get; set; }

        public object? New { get; set; }
    }
}
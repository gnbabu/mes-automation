namespace AutomationAPI.Repositories.Models
{
    public class User
    {
        public int? UserId { get; set; }
        public Guid UserGuid { get; set; }
        public string UserName { get; set; }
        public string? Password { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string? Photo { get; set; }
        public int? RoleId { get; set; }
        public string? RoleName { get; set; }
        public bool Active { get; set; }
        public int? PriorityId { get; set; }
        public string? PriorityName { get; set; }
        public DateTime? LastLogin { get; set; }
        public int? TimeZone { get; set; }
        public string? TimeZoneName { get; set; }
        public string? Teams { get; set; }
        public int? Status { get; set; }
        public string? StatusName { get; set; }
        public string? PhoneNumber { get; set; }
        public bool? TwoFactor { get; set; }
        public string? PasswordHash { get; set; }
        public int? PhotoDocumentId { get; set; }

        public string? PhotoUrl { get; set; }

    }

    public class Users
    {
        public Guid UserId { get; set; }

        public Guid ApplicationId { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string? Password { get; set; }

        public string? PasswordHash { get; set; }

        public string? PasswordSalt { get; set; }

        public string? FullName { get; set; }

        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public string? Email { get; set; }

        public Guid? RoleId { get; set; }

        public string? RoleName { get; set; }

        public bool IsApproved { get; set; }

        public bool IsLockedOut { get; set; }

        public int? PriorityId { get; set; }

        public string? PriorityName { get; set; }

        public int? Status { get; set; }

        public string? StatusName { get; set; }

        public int? TimeZoneId { get; set; }

        public string? TimeZoneName { get; set; }

        public string? TeamsProjects { get; set; }

        public string? PhoneNumber { get; set; }

        public bool TwoFactorEnabled { get; set; }

        public DateTime? LastLoginDate { get; set; }

        public DateTime? LastPasswordChangedDate { get; set; }

        public DateTime? LastLockoutDate { get; set; }

        public int FailedPasswordAttemptCount { get; set; }

        public DateTime? FailedPasswordAttemptWindowStart { get; set; }

        public string? ResetPasswordToken { get; set; }

        public DateTime? ResetPasswordExpiry { get; set; }

        public int? PhotoDocumentId { get; set; }

        public string? PhotoUrl { get; set; }

        public string? Comment { get; set; }

        public Guid? CreatedBy { get; set; }

        public DateTime? CreatedOn { get; set; }

        public Guid? LastModifiedBy { get; set; }

        public DateTime? LastModifiedOn { get; set; }

        public bool IsDeleted { get; set; }

        public List<Guid> RoleIds { get; set; } = [];

        public bool IsSso { get; set; }
    }

    public class UserStatus
    {
        public int StatusId { get; set; }
        public string StatusName { get; set; } = string.Empty;
    }
    public class AppTimeZone
    {
        public int TimeZoneId { get; set; }
        public string TimeZoneName { get; set; } = string.Empty;
        public int UTCOffsetMinutes { get; set; }
        public string? Description { get; set; }
    }
    public class PriorityStatus
    {
        public int PriorityId { get; set; }
        public string PriorityName { get; set; } = string.Empty;
    }

}

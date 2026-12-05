namespace AutomationAPI.Repositories.Models
{
    public class PasswordChangeUserModel
    {
        public Guid UserId { get; set; }

        public string PasswordHash { get; set; }
            = string.Empty;

        public bool IsApproved { get; set; }

        public bool IsLockedOut { get; set; }
    }
}

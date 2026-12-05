namespace AutomationAPI.Repositories.Models
{
    public sealed class PasswordResetUserModel
    {
        public string UserName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
    }
}

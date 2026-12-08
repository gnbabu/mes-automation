namespace AutomationAPI.Repositories.Models
{
    public sealed class LoginAliasCredentialsResponse
    {
        public int LoginUserId { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string? TotpSecret { get; set; }

        public int AuthenticationTypeId { get; set; }
    }
}
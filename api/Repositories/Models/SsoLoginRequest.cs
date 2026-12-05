namespace AutomationAPI.Repositories.Models
{
    public class SsoLoginRequest
    {
        public string Email { get; set; } = string.Empty;

        public string? DisplayName { get; set; }

        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public string EntraObjectId { get; set; } = string.Empty;

        public string EntraTenantId { get; set; } = string.Empty;

        public string? EmployeeId { get; set; }
    }
}

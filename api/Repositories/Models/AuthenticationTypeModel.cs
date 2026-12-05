namespace AutomationAPI.Repositories.Models
{
    public class AuthenticationTypeModel
    {
        public int AuthenticationTypeId { get; set; }

        public string AuthenticationTypeName { get; set; } =
            string.Empty;

        public string? Description { get; set; }

        public bool IsActive { get; set; }
    }
}

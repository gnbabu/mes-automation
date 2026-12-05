namespace AutomationAPI.Repositories.Models
{
    public class UpdateOwnProfileRequest
    {
        public IFormFile? Photo { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        public int? TimeZone { get; set; }
    }
}
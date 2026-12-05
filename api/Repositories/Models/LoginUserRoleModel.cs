namespace AutomationAPI.Repositories.Models
{
    public class LoginUserRoleModel
    {
        public int LoginUserRoleId { get; set; }

        public string RoleName { get; set; } =
            string.Empty;

        public string? Description { get; set; }

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; }
    }
}

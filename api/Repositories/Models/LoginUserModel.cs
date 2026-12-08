using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AutomationAPI.Repositories.Models
{
    public class LoginUserModel
    {
        public int LoginUserId { get; set; }

        public int EnvironmentId { get; set; }

        public string? EnvironmentName { get; set; }

        public Guid? PortalUserId { get; set; }

        public string? PortalUserName { get; set; }

        public int AuthenticationTypeId { get; set; }

        public string AuthenticationTypeName { get; set; } =
            string.Empty;

        public string UserRole { get; set; } =
            string.Empty;

        public string UserName { get; set; } =
            string.Empty;

        public string SecretId { get; set; } =
            string.Empty;

        public int AssignedTestCaseCount { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }
    }

    public class LoginUserRequestDto
    {
        public int? LoginUserId { get; set; }

        [Range(1, int.MaxValue)]
        public int EnvironmentId { get; set; }

        public Guid? PortalUserId { get; set; }

        [Range(1, int.MaxValue)]
        public int AuthenticationTypeId { get; set; }

        [Required]
        [MaxLength(50)]
        public string UserRole { get; set; } =
            string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserName { get; set; } =
            string.Empty;

        public string? Password { get; set; }

        public bool? IsActive { get; set; }

        public Guid? CreatedBy { get; set; }

        public Guid? ModifiedBy { get; set; }

        public string? TotpSecret { get; set; }
    }

    public class LoginUserCredentials
    {
        public int LoginUserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public string? TotpSecret { get; set; }
    }

}

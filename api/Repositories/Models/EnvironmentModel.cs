using System.ComponentModel.DataAnnotations;

namespace AutomationAPI.Repositories.Models
{
    public class EnvironmentModel
    {
        public int EnvironmentId { get; set; }

        public string EnvironmentName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsActive { get; set; }

        public string? EnvironmentUrl { get; set; }

        public bool RequiresAuthentication { get; set; } = true;

        public bool EnableSso { get; set; }

        // Changed from INT to UNIQUEIDENTIFIER
        public Guid CreatedBy { get; set; }

        public DateTime CreatedOn { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? ModifiedByName { get; set; }

        public int ReleaseCount { get; set; }

        public string? HeaderColorStart { get; set; }

        public string? HeaderColorEnd { get; set; }
    }

    public class EnvironmentRequestDto
    {
        public int? EnvironmentId { get; set; }

        [Required]
        [MaxLength(50)]
        public string EnvironmentName { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? Description { get; set; }

        [MaxLength(500)]
        public string? EnvironmentUrl { get; set; }

        public bool? RequiresAuthentication { get; set; }

        public bool? EnableSso { get; set; }

        public string? HeaderColorStart { get; set; }

        public string? HeaderColorEnd { get; set; }

        // Changed from INT to UNIQUEIDENTIFIER
        public Guid CreatedBy { get; set; }

        public bool? IsActive { get; set; }

        // Changed from INT? to UNIQUEIDENTIFIER?
        public Guid? ModifiedBy { get; set; }
    }
}
namespace AutomationAPI.Repositories.Models
{
    public class ReleaseStatusRequest
    {
        public bool IsActive { get; set; }
        public Guid ModifiedBy { get; set; }
    }
}

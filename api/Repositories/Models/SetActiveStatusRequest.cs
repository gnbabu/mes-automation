namespace AutomationAPI.Repositories.Models
{
    public class SetActiveStatusRequest
    {
        public bool isApproved { get; set; }
        public Guid UserId { get; set; }
    }
}

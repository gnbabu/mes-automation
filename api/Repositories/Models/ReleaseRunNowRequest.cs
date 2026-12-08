namespace AutomationAPI.Repositories.Models
{
    public class ReleaseRunNowRequest
    {
        public int ReleaseId { get; set; }

        public string Browser { get; set; } = string.Empty;
    }
}
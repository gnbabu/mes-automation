namespace AutomationAPI.Repositories.Models
{
    public class ReleaseTestSuiteRequest
    {
        public int TestSuiteId { get; set; }

        public Guid AddedBy { get; set; }
    }
}
namespace AutomationAPI.Repositories.Models
{
    public class ReleaseBulkTestSuiteRequest
    {
        public List<int> TestSuiteIds { get; set; }
            = new();

        public Guid AddedBy { get; set; }
    }
}
namespace AutomationAPI.Repositories.Models
{
    public class ReleaseBulkTestCaseRequest
    {
        public List<int> TestCaseIds { get; set; }

        public Guid AddedBy { get; set; }
    }
}
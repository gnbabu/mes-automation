namespace AutomationAPI.Repositories.Models
{
    public class ReleaseTestCaseRequest
    {
        public int TestCaseId { get; set; }

        public Guid AddedBy { get; set; }
    }
}
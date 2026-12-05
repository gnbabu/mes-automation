namespace AutomationAPI.Repositories.Models
{

    public class TestCaseRequestModel
    {
        public int TestCaseId { get; set; }

        public string? TestCaseDescription { get; set; }

        public string TestCaseStatus { get; set; }

        public string? ClassName { get; set; }

        public string? LibraryName { get; set; }

        public string? MethodName { get; set; }

        public string? Priority { get; set; }
    }

}

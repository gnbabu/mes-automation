namespace AutomationAPI.Repositories.Models
{
    public class LoginAliasTestCaseAssignmentPagedResult
    {
        public List<LoginAliasTestCaseAssignmentModel> Items { get; set; }
            = new();

        public int TotalCount { get; set; }

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalPages { get; set; }
    }
}
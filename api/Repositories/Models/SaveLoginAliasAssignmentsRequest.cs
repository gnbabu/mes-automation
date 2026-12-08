namespace AutomationAPI.Repositories.Models
{
    public class SaveLoginAliasAssignmentsRequest
    {
        public List<LoginAliasAssignmentItem> Bindings { get; set; }
            = new();
    }

    public class LoginAliasAssignmentItem
    {
        public string Alias { get; set; } = string.Empty;

        public int LoginUserId { get; set; }
    }
}
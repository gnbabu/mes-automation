namespace AutomationAPI.Repositories.Models
{
    public class AssignedLoginAliasModel
    {
        public int TestCaseAssignmentLoginUserId { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public string LoginAlias { get; set; } = string.Empty;

        public int LoginUserId { get; set; }

        public string UserName { get; set; } = string.Empty;

        public string UserRole { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public int AuthenticationTypeId { get; set; }

        public string AuthenticationTypeName { get; set; }
            = string.Empty;
    }
}
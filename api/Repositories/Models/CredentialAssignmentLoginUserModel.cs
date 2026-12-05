namespace AutomationAPI.Repositories.Models
{
    public class CredentialAssignmentLoginUserModel
    {
        public int TestCaseAssignmentLoginUserId { get; set; }

        public int LoginUserId { get; set; }

        public string LoginUserName { get; set; } =
            string.Empty;

        public string LoginUserRole { get; set; } =
            string.Empty;

        public int AuthenticationTypeId { get; set; }

        public string AuthenticationTypeName { get; set; } =
            string.Empty;

        public bool IsPrimary { get; set; }

        public bool IsSelectedCredential { get; set; }
    }
}
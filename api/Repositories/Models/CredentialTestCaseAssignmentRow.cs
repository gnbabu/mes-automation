namespace AutomationAPI.Repositories.Models
{
    internal class CredentialTestCaseAssignmentRow
    {
        public int AssignmentTestCaseId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; } =
            string.Empty;

        public string? TestCaseNumber { get; set; }

        public Guid? AssignedUserId { get; set; }

        public string? AssignedUserName { get; set; }

        public int? TestCaseAssignmentLoginUserId { get; set; }

        public int? LoginUserId { get; set; }

        public string? LoginUserName { get; set; }

        public string? LoginUserRole { get; set; }

        public int? AuthenticationTypeId { get; set; }

        public string? AuthenticationTypeName { get; set; }

        public bool IsPrimary { get; set; }

        public bool IsSelectedCredential { get; set; }
    }
}
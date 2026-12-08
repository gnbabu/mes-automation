namespace AutomationAPI.Repositories.Models
{
    public class CredentialTestCaseAssignmentModel
    {
        public int AssignmentTestCaseId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; } =
            string.Empty;

        public string? TestCaseNumber { get; set; }

        public Guid? AssignedUserId { get; set; }

        public string? AssignedUserName { get; set; }

        public int TestSuiteId { get; set; }

        public string ActiveLocationPath { get; set; } = string.Empty;

        public string EntryAssembly { get; set; } = string.Empty;

        public string EntryClass { get; set; } = string.Empty;

        public string EntryMethod { get; set; } = string.Empty;

        public List<string> RequiredLogins { get; set; } = new();

        public List<CredentialAssignmentLoginUserModel>
            AssignedCredentials
        { get; set; } = [];

        public int AssignedCredentialCount =>
            AssignedCredentials.Count;

        public bool IsAssignedToSelectedCredential =>
            AssignedCredentials.Any(
                credential =>
                    credential.IsSelectedCredential);

        public bool IsSelectedCredentialPrimary =>
            AssignedCredentials.Any(
                credential =>
                    credential.IsSelectedCredential &&
                    credential.IsPrimary);
    }
}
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
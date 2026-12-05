namespace AutomationAPI.Repositories.Models
{
    public class CredentialConfigurationSummaryModel
    {
        public int CredentialCount { get; set; }

        public int AuthenticationTypeCount { get; set; }

        public int AssignedTestCaseCount { get; set; }
    }
}
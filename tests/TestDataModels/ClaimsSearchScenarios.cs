namespace TestDataModels
{
    public class ClaimsSearchScenarios
    {
        public ClaimsProvider Provider { get; set; } = new() { ProviderMedicaidId = "0020384" };

        public ClaimsScenario ByPayerName { get; set; } = new()
        {
            PayerName = "Ohio Department of Medicaid",
            ExpectedClaimNumber = "26273E0000366",
        };
    }

    public class ClaimsProvider
    {
        public string ProviderMedicaidId { get; set; } = "";
    }

    public class ClaimsScenario
    {
        public string PayerName { get; set; } = "";
        public string RaDate { get; set; } = "";
        public string ExpectedClaimNumber { get; set; } = "";
    }
}

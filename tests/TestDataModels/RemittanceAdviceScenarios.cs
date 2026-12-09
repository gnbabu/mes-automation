using System;

namespace TestDataModels
{
    public class RemittanceAdviceScenarios
    {
        public RemittanceAdviceProvider Provider { get; set; } = new() { ProviderMedicaidId = "0020384" };

        public RemittanceAdviceScenario ByPayerAndRaNumber { get; set; } = new()
        {
            DestinationPayerName = "Humana Health Plan of Ohio, Inc",
            RANumber = "000302047",
        };

        public RemittanceAdviceScenario UnknownRaNumber { get; set; } = new()
        {
            DestinationPayerName = "Humana Health Plan of Ohio, Inc",
            RANumber = "RA-DOES-NOT-EXIST-000000",
        };
    }

    public class RemittanceAdviceProvider
    {
        public string ProviderMedicaidId { get; set; } = "";
    }

    public class RemittanceAdviceScenario
    {
        public string DestinationPayerName { get; set; } = "";
        public string RANumber { get; set; } = "";
        public string ICN { get; set; } = "";
        public DateTime? DateAvailableFrom { get; set; }
        public DateTime? DateAvailableTo { get; set; }
        public string ExpectedMessage { get; set; } = "";
    }
}

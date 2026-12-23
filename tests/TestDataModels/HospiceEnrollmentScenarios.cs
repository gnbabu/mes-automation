namespace TestDataModels
{
    public class HospiceEnrollmentScenarios
    {
        public HospiceProvider Provider { get; set; } = new() { ProviderMedicaidId = "0062805" };

        public HospiceScenario CheckEligibility { get; set; } = new()
        {
            HospiceTrackingNumber = "133438",
            FromDos = "01/01/2026",
            ToDos = "12/31/2026",
        };
    }

    public class HospiceProvider
    {
        public string ProviderMedicaidId { get; set; } = "";
    }

    public class HospiceScenario
    {
        public string HospiceTrackingNumber { get; set; } = "";
        public string FromDos { get; set; } = "";
        public string ToDos { get; set; } = "";
    }
}

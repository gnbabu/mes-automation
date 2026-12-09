using System;

namespace TestDataModels
{
    public class OrpSearchScenarios
    {
        public OrpProvider Provider { get; set; } = new() { ProviderMedicaidId = "0020384" };

        public OrpScenario ByNpiAndDateOfService { get; set; } = new()
        {
            Npi = "1962306258",
            DateOfService = new DateTime(2026, 12, 8),
        };
    }

    public class OrpProvider
    {
        public string ProviderMedicaidId { get; set; } = "";
    }

    public class OrpScenario
    {
        public string Npi { get; set; } = "";
        public DateTime? DateOfService { get; set; }
    }
}

namespace TestDataModels
{
    public class ProviderSpecialtySearchScenarios
    {
        public ProviderSpecialtyScenario ByMedicaidId { get; set; } = new()
        {
            MedicaidId = "0020384",
        };
    }

    public class ProviderSpecialtyScenario
    {
        public string MedicaidId { get; set; } = "";
    }
}

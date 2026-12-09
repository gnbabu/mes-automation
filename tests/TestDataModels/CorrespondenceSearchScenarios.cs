namespace TestDataModels
{
    public class CorrespondenceSearchScenarios
    {
        public CorrespondenceProvider Provider { get; set; } = new() { ProviderMedicaidId = "0020384" };

        public CorrespondenceScenario EnrollmentNotifications { get; set; } = new()
        {
            CorrespondenceType = "Enrollment Notifications",
            ExpectedSubject = "Ohio Medicaid Provider Application Received",
        };
    }

    public class CorrespondenceProvider
    {
        public string ProviderMedicaidId { get; set; } = "";
    }

    public class CorrespondenceScenario
    {
        public string CorrespondenceType { get; set; } = "";
        public string ExpectedSubject { get; set; } = "";
    }
}

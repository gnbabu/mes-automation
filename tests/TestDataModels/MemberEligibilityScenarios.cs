using System;

namespace TestDataModels
{
    public class MemberEligibilityScenarios
    {
        private const string KnownMember = "107134213199";
        private static readonly DateTime KnownMemberDob = new(2004, 04, 07);
        private static readonly DateTime FromDos = new(2026, 12, 1);
        private static readonly DateTime ToDos = new(2026, 12, 1);

        public EligibilityProvider Provider { get; set; } = new()
        {
            ProviderMedicaidId = "2422659",
        };

        public EligibilityScenario Baseline { get; set; } = Search(KnownMember, KnownMemberDob);
        public EligibilityScenario Member1 { get; set; } = Search("107134213199", new DateTime(2004, 04, 07));
        public EligibilityScenario Member2 { get; set; } = Search("107134213199", new DateTime(2004, 04, 07));
        public EligibilityScenario Member3 { get; set; } = Search("108231225599", new DateTime(2007, 11, 09));
        public EligibilityScenario Member4 { get; set; } = Search("108231225599", new DateTime(2011, 11, 09));

        public EligibilityScenario UnknownMedicaidId { get; set; } = Search("999999999999", KnownMemberDob, expectedMessage: "No records returned");
        public EligibilityScenario WrongDateOfBirth { get; set; } = Search(KnownMember, new DateTime(1980, 1, 1), expectedMessage: "No records returned");
        public EligibilityScenario MissingMedicaidId { get; set; } = Search("", KnownMemberDob, expectedMessage: "Please Enter Medicaid Billing Number or SSN");
        public EligibilityScenario MissingDateOfBirth { get; set; } = Search(KnownMember, null, expectedMessage: "Please Enter Date Of Birth");
        public EligibilityScenario FromAfterToDos { get; set; } = Search(KnownMember, KnownMemberDob, ToDos.AddDays(1), FromDos, "To DOS must be greater than From DOS");
        public EligibilityScenario InvalidMedicaidIdFormat { get; set; } = Search("12AB", KnownMemberDob, expectedMessage: "12-digit number is required");

        private static EligibilityScenario Search(string medicaidId, DateTime? dateOfBirth, DateTime? from = null, DateTime? to = null, string expectedMessage = "") => new()
        {
            MedicaidBillingNumber = medicaidId,
            DateOfBirth = dateOfBirth,
            FromDateOfService = from ?? FromDos,
            ToDateOfService = to ?? ToDos,
            ExpectedMessage = expectedMessage,
        };
    }

    public class EligibilityScenario
    {
        public string MedicaidBillingNumber { get; set; } = "";
        public string Ssn { get; set; } = "";
        public DateTime? DateOfBirth { get; set; }
        public DateTime? FromDateOfService { get; set; }
        public DateTime? ToDateOfService { get; set; }
        public string ExpectedMessage { get; set; } = "";
    }
}

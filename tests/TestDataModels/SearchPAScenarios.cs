using System;

namespace TestDataModels
{
    public class SearchPAScenarios
    {
        private const string Dental = "Dental";
        private const string Wheelchairs = "Wheelchairs";
        private const string HospitalInpatient = "Hospital Inpatient";
        private const string DentalCode = "03";
        private const string WheelchairsCode = "19";
        private const string HospitalInpatientCode = "34";
        private const string KnownDentalPa = "AUTHT0000897495";
        private const string KnownMember = "105841953099";

        public SearchPAProvider Provider { get; set; } = new() { ProviderMedicaidId = "5172389" };

        public SearchPAScenario PayerOnly { get; set; } = new();

        public SearchPAScenario Approved { get; set; } = ByStatus("Approved", "APPROVED");
        public SearchPAScenario Pend { get; set; } = ByStatus("Pend", "PEND");
        public SearchPAScenario Saved { get; set; } = ByStatus("Saved", "SAVED", allowNoResults: true);

        public SearchPAScenario DentalType { get; set; } = ByType(Dental, DentalCode, "D");
        public SearchPAScenario WheelchairsType { get; set; } = ByType(Wheelchairs, WheelchairsCode);
        public SearchPAScenario HospitalInpatientType { get; set; } = ByType(HospitalInpatient, HospitalInpatientCode);

        public SearchPAScenario DentalApproved { get; set; } = Combo(Dental, DentalCode, "Approved", "APPROVED", "D");
        public SearchPAScenario DentalPend { get; set; } = Combo(Dental, DentalCode, "Pend", "PEND", "D");
        public SearchPAScenario DentalSaved { get; set; } = Combo(Dental, DentalCode, "Saved", "SAVED", "D", allowNoResults: true);
        public SearchPAScenario WheelchairsApproved { get; set; } = Combo(Wheelchairs, WheelchairsCode, "Approved", "APPROVED");
        public SearchPAScenario WheelchairsPend { get; set; } = Combo(Wheelchairs, WheelchairsCode, "Pend", "PEND");
        public SearchPAScenario WheelchairsSaved { get; set; } = Combo(Wheelchairs, WheelchairsCode, "Saved", "SAVED", allowNoResults: true);
        public SearchPAScenario HospitalInpatientApproved { get; set; } = Combo(HospitalInpatient, HospitalInpatientCode, "Approved", "APPROVED");
        public SearchPAScenario HospitalInpatientPend { get; set; } = Combo(HospitalInpatient, HospitalInpatientCode, "Pend", "PEND");
        public SearchPAScenario HospitalInpatientSaved { get; set; } = Combo(HospitalInpatient, HospitalInpatientCode, "Saved", "SAVED", allowNoResults: true);

        public SearchPAScenario ByPaNumber { get; set; } = new() { PriorAuthorizationNumber = KnownDentalPa };
        public SearchPAScenario ByMedicaidId { get; set; } = new() { MedicaidBillingNumber = KnownMember };
        public SearchPAScenario MaxRecords { get; set; } = new() { MaxRecords = "5" };
        public SearchPAScenario Clear { get; set; } = new() { Status = "Approved", AssignmentType = Dental };

        public SearchPAScenario MissingPayer { get; set; } = new() { PayerName = "None Selected", ExpectedMessage = "Payer Name is required" };
        public SearchPAScenario UnknownPaNumber { get; set; } = new() { PriorAuthorizationNumber = "AUTHT9999999999", ExpectedMessage = "No search results found" };
        public SearchPAScenario InvalidMedicaidId { get; set; } = new() { MedicaidBillingNumber = "12AB" };
        public SearchPAScenario EffectiveAfterExpiration { get; set; } = new()
        {
            PAEffectiveDate = new DateTime(2026, 12, 31),
            PAExpirationDate = new DateTime(2026, 1, 1),
            ExpectedMessage = "PA Expiry Date should be greater than PA Effective Date",
        };
        public SearchPAScenario PaNumberTypeMismatch { get; set; } = new()
        {
            PriorAuthorizationNumber = KnownDentalPa,
            AssignmentType = HospitalInpatient,
            ExpectedAssignmentTypeCode = HospitalInpatientCode,
            ExpectedMessage = "No search results found",
        };
        public SearchPAScenario FutureDateOfBirth { get; set; } = new() { DateOfBirth = DateTime.Today.AddYears(1).Date };

        private static SearchPAScenario ByStatus(string status, string expectedStatus, bool allowNoResults = false) => new()
        {
            Status = status,
            ExpectedStatus = expectedStatus,
            AllowNoResults = allowNoResults,
        };

        private static SearchPAScenario ByType(string assignmentType, string code, string procedurePrefix = "") => new()
        {
            AssignmentType = assignmentType,
            ExpectedAssignmentTypeCode = code,
            ExpectedProcedurePrefix = procedurePrefix,
        };

        private static SearchPAScenario Combo(string assignmentType, string code, string status, string expectedStatus, string procedurePrefix = "", bool allowNoResults = false) => new()
        {
            AssignmentType = assignmentType,
            ExpectedAssignmentTypeCode = code,
            ExpectedProcedurePrefix = procedurePrefix,
            Status = status,
            ExpectedStatus = expectedStatus,
            AllowNoResults = allowNoResults,
        };
    }

    public class SearchPAProvider
    {
        public string ProviderMedicaidId { get; set; } = "";
    }

    public class SearchPAScenario
    {
        public string PriorAuthorizationNumber { get; set; } = "";
        public string PatientTrackingNumber { get; set; } = "";
        public string MedicaidBillingNumber { get; set; } = "";
        public string IcdProcedureCode { get; set; } = "";
        public DateTime? DateOfBirth { get; set; }
        public string ProcedureCode { get; set; } = "";
        public DateTime? PASubmissionDate { get; set; }
        public string RevenueCode { get; set; } = "";
        public string Status { get; set; } = "";
        public string DiagnosisCode { get; set; } = "";
        public string OrderingProviderNpi { get; set; } = "";
        public DateTime? PAEffectiveDate { get; set; }
        public string PayerName { get; set; } = "Ohio Department of Medicaid";
        public DateTime? PAExpirationDate { get; set; }
        public string AssignmentType { get; set; } = "";
        public string MaxRecords { get; set; } = "";

        public string ExpectedStatus { get; set; } = "";
        public string ExpectedAssignmentTypeCode { get; set; } = "";
        public string ExpectedProcedurePrefix { get; set; } = "";
        public bool AllowNoResults { get; set; }
        public bool EnforceFilterMatch { get; set; }
        public string ExpectedMessage { get; set; } = "";
    }
}

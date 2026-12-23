namespace TestDataModels
{
    // Test data for TC.ProviderDataEntry CreateNewProvider (flow name "ProviderRegistration").
    // One property per registration screen, in workflow order. Every section defaults to the
    // values the test used before it loaded data, so a test case only needs to save the sections
    // it wants to change (usually just NewProvider: a fresh NPI/Tax ID and name each run).
    public class ProviderRegistration
    {
        public NewProviderDTO NewProvider { get; set; } = new();
        public ProviderInformationDTO ProviderInformation { get; set; } = new();
        public ProviderContactInfo PrimaryContact { get; set; } = new();
        public PrimaryAddressServiceDTO PrimaryServiceAddress { get; set; } = new();
        public BillingAndPaymentAddressDTO BillingAndPaymentAddress { get; set; } = new();
        public CorrespondenceAddressDTO CorrespondenceAddress { get; set; } = new();
        public OtherServiceLocationsDTO OtherServiceLocations { get; set; } = new();
        public Adress1099 Address1099 { get; set; } = new();
        public HomeOfficeAddressDTO HomeOfficeAddress { get; set; } = new();
        public SpecialitiesDTO Specialties { get; set; } = new();
        public TaxonomiesDTO Taxonomies { get; set; } = new();
        public ProfessionalLicenses ProfessionalLicenses { get; set; } = new();
        public BoardCertificateDTO BoardCertification { get; set; } = new();
        public CLIACertificationsDTO CLIACertifications { get; set; } = new();
        public MediCareNumberDTO MedicareNumber { get; set; } = new();
        public GroupFacilityHospital GroupFacilityHospitalAffiliations { get; set; } = new();
        public MCPAffiliationDTO MCPAffiliation { get; set; } = new();
        public StateCDSNumberDTO StateCDSNumber { get; set; } = new();
        public FederalDEARegistrationDTO FederalDEARegistration { get; set; } = new();
        public ProfessionalLiabilityInsurance ProfessionalLiabilityInsurance { get; set; } = new();
        public EducationDTO Education { get; set; } = new();
        public MalPracticeClaimsHistoryDTO MalpracticeClaimsHistory { get; set; } = new();
        public WorkHistoryDTO WorkHistory { get; set; } = new();
        public W9FormDTO W9Form { get; set; } = new();
        public EFTBankingDTO EFTBanking { get; set; } = new();
        public RequiredDocumentsDTO RequiredDocuments { get; set; } = new();
        public AgreementsDTO Agreements { get; set; } = new();
        public ProviderScreeningDTO ProviderScreening { get; set; } = new();
    }

    // Provider Information screen (only filled in when the app marks the section as required).
    public class ProviderInformationDTO
    {
        public string PracticeType { get; set; } = "GENERAL HOSPITAL";
        public string OwnershipType { get; set; } = "COUNTY (GOVT)";
        public string OhioResident { get; set; } = "No";
    }

    // Provider Screening (enrollment side): license verification result and supporting document.
    public class ProviderScreeningDTO
    {
        public string VerificationResult { get; set; } = "Verified";
        public string AdverseAction { get; set; } = "Test";
        public string DocumentPath { get; set; } = @"TestFiles\SampleAttachment.pdf";
    }
}

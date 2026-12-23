using Selenium.BaseComponents.Utilities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using TestDataModels;
using System.Net.NetworkInformation;

namespace TC.ProviderDataEntry.Utilities
{
    public static class DataRepository
    {
        public static ProviderRegistration GetRegistrationData()
        {
            DataSet ds = ExcelReader.GetExcelFileAsDataSet("C:\\Projects\\RegistationTestData.xlsx", true);

            ProviderRegistration registration = new ProviderRegistration();

            var properties = typeof(ProviderRegistration).GetProperties();
            foreach (var propertyInfo in properties)
            {
                string key = propertyInfo.Name;
                DataTable dt = ds.Tables[key];

                if (key.Equals("NewProviderDTO"))
                    registration.NewProvider = Mapper.BindData<NewProviderDTO>(dt);

                if (key.Equals("ProviderContactInfo"))
                    registration.PrimaryContact = Mapper.BindData<ProviderContactInfo>(dt);

                if (key.Equals("PrimaryAddressServiceDTO"))
                    registration.PrimaryServiceAddress = Mapper.BindData<PrimaryAddressServiceDTO>(dt);

                if (key.Equals("BillingAndPaymentAddressDTO"))
                    registration.BillingAndPaymentAddress = Mapper.BindData<BillingAndPaymentAddressDTO>(dt);

                if (key.Equals("OtherServiceLocationsDTO"))
                    registration.OtherServiceLocations = Mapper.BindData<OtherServiceLocationsDTO>(dt);

                if (key.Equals("Adress1099"))
                    registration.Address1099 = Mapper.BindData<Adress1099>(dt);

                if (key.Equals("HomeOfficeAddressDTO"))
                    registration.HomeOfficeAddress = Mapper.BindData<HomeOfficeAddressDTO>(dt);

                if (key.Equals("SpecialitiesDTO"))
                    registration.Specialties = Mapper.BindData<SpecialitiesDTO>(dt);

                if (key.Equals("TaxonomiesDTO"))
                    registration.Taxonomies = Mapper.BindData<TaxonomiesDTO>(dt);

                if (key.Equals("ProfessionalLicenses"))
                    registration.ProfessionalLicenses = Mapper.BindData<ProfessionalLicenses>(dt);

                if (key.Equals("BoardCertificateDTO"))
                    registration.BoardCertification = Mapper.BindData<BoardCertificateDTO>(dt);

                if (key.Equals("CorrespondenceAddressDTO"))
                    registration.CorrespondenceAddress = Mapper.BindData<CorrespondenceAddressDTO>(dt);

                if (key.Equals("CLIACertificationsDTO"))
                    registration.CLIACertifications = Mapper.BindData<CLIACertificationsDTO>(dt);

                if (key.Equals("MediCareNumberDTO"))
                    registration.MedicareNumber = Mapper.BindData<MediCareNumberDTO>(dt);

                if (key.Equals("GroupFacilityHospital"))
                    registration.GroupFacilityHospitalAffiliations = Mapper.BindData<GroupFacilityHospital>(dt);

                if (key.Equals("MCPAffiliationDTO"))
                    registration.MCPAffiliation = Mapper.BindData<MCPAffiliationDTO>(dt);

                if (key.Equals("StateCDSNumberDTO"))
                    registration.StateCDSNumber = Mapper.BindData<StateCDSNumberDTO>(dt);

                if (key.Equals("FederalDEARegistrationDTO"))
                    registration.FederalDEARegistration = Mapper.BindData<FederalDEARegistrationDTO>(dt);

                if (key.Equals("ProfessionalLiabilityInsurance"))
                    registration.ProfessionalLiabilityInsurance = Mapper.BindData<ProfessionalLiabilityInsurance>(dt);

                if (key.Equals("EducationDTO"))
                    registration.Education = Mapper.BindData<EducationDTO>(dt);

                if (key.Equals("MalPracticeClaimsHistoryDTO"))
                    registration.MalpracticeClaimsHistory = Mapper.BindData<MalPracticeClaimsHistoryDTO>(dt);

                if (key.Equals("WorkHistoryDTO"))
                    registration.WorkHistory = Mapper.BindData<WorkHistoryDTO>(dt);

                if (key.Equals("W9FormDTO"))
                    registration.W9Form = Mapper.BindData<W9FormDTO>(dt);

                if (key.Equals("EFTBankingDTO"))
                    registration.EFTBanking = Mapper.BindData<EFTBankingDTO>(dt);

                if (key.Equals("RequiredDocumentsDTO"))
                    registration.RequiredDocuments = Mapper.BindData<RequiredDocumentsDTO>(dt);

                if (key.Equals("AgreementsDTO"))
                    registration.Agreements = Mapper.BindData<AgreementsDTO>(dt);
            }

            return registration;
        }

        public static object GetAutomationData(string flowName)
        {

            APIGatway aPIGatway = new APIGatway();
            List<AutomationData> automationDatas = aPIGatway.GetAutomationData(flowName).Result;

            if (automationDatas != null && automationDatas.Count() > 0 && flowName.Equals("Registration"))
            {
               ProviderRegistration registration = new ProviderRegistration();

                foreach (AutomationData data in automationDatas)
                {
                    string key = data.SectionName;
                    List<AutomationContent> dt = data.automationContents;


                    if (key.Equals("NewProviderDTO"))
                        registration.NewProvider = Mapper.BindData<NewProviderDTO>(dt);

                    if (key.Equals("ProviderContactInfo"))
                        registration.PrimaryContact = Mapper.BindData<ProviderContactInfo>(dt);

                    if (key.Equals("PrimaryAddressServiceDTO"))
                        registration.PrimaryServiceAddress = Mapper.BindData<PrimaryAddressServiceDTO>(dt);

                    if (key.Equals("BillingAndPaymentAddressDTO"))
                        registration.BillingAndPaymentAddress = Mapper.BindData<BillingAndPaymentAddressDTO>(dt);

                    if (key.Equals("OtherServiceLocationsDTO"))
                        registration.OtherServiceLocations = Mapper.BindData<OtherServiceLocationsDTO>(dt);

                    if (key.Equals("Adress1099"))
                        registration.Address1099 = Mapper.BindData<Adress1099>(dt);

                    if (key.Equals("HomeOfficeAddressDTO"))
                        registration.HomeOfficeAddress = Mapper.BindData<HomeOfficeAddressDTO>(dt);

                    if (key.Equals("SpecialitiesDTO"))
                        registration.Specialties = Mapper.BindData<SpecialitiesDTO>(dt);

                    if (key.Equals("TaxonomiesDTO"))
                        registration.Taxonomies = Mapper.BindData<TaxonomiesDTO>(dt);

                    if (key.Equals("ProfessionalLicenses"))
                        registration.ProfessionalLicenses = Mapper.BindData<ProfessionalLicenses>(dt);

                    if (key.Equals("BoardCertificateDTO"))
                        registration.BoardCertification = Mapper.BindData<BoardCertificateDTO>(dt);

                    if (key.Equals("CorrespondenceAddressDTO"))
                        registration.CorrespondenceAddress = Mapper.BindData<CorrespondenceAddressDTO>(dt);

                    if (key.Equals("CLIACertificationsDTO"))
                        registration.CLIACertifications = Mapper.BindData<CLIACertificationsDTO>(dt);

                    if (key.Equals("MediCareNumberDTO"))
                        registration.MedicareNumber = Mapper.BindData<MediCareNumberDTO>(dt);

                    if (key.Equals("GroupFacilityHospital"))
                        registration.GroupFacilityHospitalAffiliations = Mapper.BindData<GroupFacilityHospital>(dt);

                    if (key.Equals("MCPAffiliationDTO"))
                        registration.MCPAffiliation = Mapper.BindData<MCPAffiliationDTO>(dt);

                    if (key.Equals("StateCDSNumberDTO"))
                        registration.StateCDSNumber = Mapper.BindData<StateCDSNumberDTO>(dt);

                    if (key.Equals("FederalDEARegistrationDTO"))
                        registration.FederalDEARegistration = Mapper.BindData<FederalDEARegistrationDTO>(dt);

                    if (key.Equals("ProfessionalLiabilityInsurance"))
                        registration.ProfessionalLiabilityInsurance = Mapper.BindData<ProfessionalLiabilityInsurance>(dt);

                    if (key.Equals("EducationDTO"))
                        registration.Education = Mapper.BindData<EducationDTO>(dt);

                    if (key.Equals("MalPracticeClaimsHistoryDTO"))
                        registration.MalpracticeClaimsHistory = Mapper.BindData<MalPracticeClaimsHistoryDTO>(dt);

                    if (key.Equals("WorkHistoryDTO"))
                        registration.WorkHistory = Mapper.BindData<WorkHistoryDTO>(dt);

                    if (key.Equals("W9FormDTO"))
                        registration.W9Form = Mapper.BindData<W9FormDTO>(dt);

                    if (key.Equals("EFTBankingDTO"))
                        registration.EFTBanking = Mapper.BindData<EFTBankingDTO>(dt);

                    if (key.Equals("RequiredDocumentsDTO"))
                        registration.RequiredDocuments = Mapper.BindData<RequiredDocumentsDTO>(dt);

                    if (key.Equals("AgreementsDTO"))
                        registration.Agreements = Mapper.BindData<AgreementsDTO>(dt);
                }

                return registration;
            }
           return null;
        }

    }
}
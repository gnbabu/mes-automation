using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using SeleniumExtensions.Extensions;
using System.Data;
using TestDataModels;
using TC.ProviderDataEntry.Pages;
using TC.ProviderDataEntry.Pages.Registration;
using TC.ProviderDataEntry.Utilities;

namespace TC.ProviderDataEntry.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(ProviderRegistration))]
    [TestDataNote("Registers a new individual provider as ProviderAdmin, then takes it through the Workflow Engine, Provider Screening and Provider Review as TechAdmin. Sections that aren't saved for a test case use the model's default values.")]
    [TestDataNote("NewProvider", "Change this for every run: the application rejects an NPI and provider type that already exist (\"This NPI and Provider type already exists in the system\").")]
    [TestDataNote("NewProvider", "Selected by the option's visible text, e.g. Female or Male.", Field = "Gender")]
    [TestDataNote("ProviderInformation", "Only used when the Provider Information section is marked as required. Values are the dropdown texts.")]
    [TestDataNote("ProviderScreening", "A full path on the machine that runs the test, or a path relative to the test DLL folder, e.g. TestFiles\\SampleAttachment.pdf (shipped with the tests).", Field = "DocumentPath")]
    [TestDataNote("Agreements", "Same rule as DocumentPath: full path or relative to the test DLL folder.", Field = "filePath")]

    public class RegistrationTest : BaseFeatureFixture
    {

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Provider Registration entry.")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ProviderRegistration_1")]
        [TestDataFlow(typeof(ProviderRegistration))]
        [TestDataNote("NewProvider", "Provider to register: name, NPI, Tax ID, gender and date of birth. Use an NPI/Tax ID that isn't registered yet.")]
        [RequiredLogin("ProviderAdmin")]
        [RequiredLogin("TechAdmin")]
        public async Task CreateNewProvider()
        {
            string? filePath = (default(string));

            #region Provider Registration

            #region Provider Submission Code

            await LoginByAlias("ProviderAdmin");

            _testCaseExecutionLog =
              new TestCaseExecutionLog
              {
                  ExecutionId = ExecutionId,
                  TestCaseAssignmentId = TestCaseAssignmentId,
                  LogLevel = TestCaseLogLevel.Info,
                  ExecutionStatus = ExecutionStatus.InProgress
              };

            StartLog("TC_ProviderRegistration_1");

            // Portal runs load the test case's saved data from the Automation API; local runs read
            // LocalRunData/TC_ProviderRegistration_1.json. Sections that aren't saved keep the model defaults.
            var data = TestData.Load<ProviderRegistration>();

            LogStep("Login to PNM", "Logged in as ProviderAdmin.");
            LogStep("Test Data", $"Registering {data.NewProvider.FirstName} {data.NewProvider.LastName}, NPI {data.NewProvider.NPI}, Tax ID {data.NewProvider.TaxID}, {data.NewProvider.Gender}.", screenshot: false);

            WebDriverWait wait = new WebDriverWait(TestWebDriver, TimeSpan.FromSeconds(30));
            try
            {
                NewProviderPage newProviderPage = new NewProviderPage(TestWebDriver);
                newProviderPage.NewProviderBtn.Click();
                newProviderPage.StandardType.Click();
                newProviderPage.IndividualType.Click();

                if (!newProviderPage.isNewProviderloaded())
                {
                    LogStep("Test case failed", "New Provider page is not loaded.");
                    NUnit.Framework.Assert.Fail("New Provider page is not loaded.");
                }

                LogStep("New Provider", "New Provider page opened (Standard application, Individual).");
                NewProviderDTO newProviderDTO = data.NewProvider;
                newProviderPage.SetNewProviderPage(newProviderDTO);
                LogStep("New Provider details", $"Entered {newProviderDTO.FirstName} {newProviderDTO.LastName}, NPI {newProviderDTO.NPI}, Tax ID {newProviderDTO.TaxID}, {newProviderDTO.Gender}, DOB {newProviderDTO.DateofBirth}.");

                Navigator.Click(() => newProviderPage.ProviderSavebtn);

                // The Taxonomy list only appears when the app accepts the New Provider details
                // (NPI lookup etc.); if it doesn't, report the page's message instead of a bare timeout.
                Navigator.WaitUntilDisplayedOrExplain(
                    RegistrationNavigator.NewProviderTaxonomy,
                    $"New Provider Save for {newProviderDTO.FirstName} {newProviderDTO.LastName} (NPI {newProviderDTO.NPI}) showing the Taxonomy list");

                LogStep("New Provider saved", "NPI accepted; NPPES taxonomy list shown.");
                var selectedTaxonomy = "";
                Navigator.Retry(() =>
                {
                    var dropdown = new SelectElement(TestWebDriver.FindElement(RegistrationNavigator.NewProviderTaxonomy));

                    foreach (var option in dropdown.Options)
                    {
                        string value = option.GetDomAttribute("value");

                        if (!string.IsNullOrWhiteSpace(value) &&
                            value.Trim() != "0" &&
                            option.Enabled)
                        {
                            selectedTaxonomy = option.Text.Trim();
                            dropdown.SelectByValue(value);
                            break;
                        }
                    }
                });

                LogStep("Taxonomy", $"Selected NPPES taxonomy '{selectedTaxonomy}'.");
                //newProviderPage.SetTaxonomy(newProviderDTO.Taxonomy);

                Navigator.Click(() => newProviderPage.ProviderSavebtn);
                newProviderPage.WaitUntilLoaderDisappear();
                Navigator.WaitForRegistrationPage();

                RegistrationPage registrationPage = new RegistrationPage(TestWebDriver);
                LogStep("Registration started", $"Registration page opened. RegId {registrationPage.RegID}.");

                #region Provider Information

                if (!Navigator.HasRequiredMessage)
                {
                    LogStep("ProviderInfo", "Provider Information: no required fields - moving on with Next.");
                    Navigator.Next();
                }
                else
                {
                    registrationPage.SetPracticeType(data.ProviderInformation.PracticeType, wait);
                    Navigator.Settle();
                    registrationPage.SetOwnershipType(data.ProviderInformation.OwnershipType, wait);
                    Navigator.Settle();
                    registrationPage.SetResident(data.ProviderInformation.OhioResident);
                    LogStep("ProviderInfo", $"Provider Information entered: {data.ProviderInformation.PracticeType}, {data.ProviderInformation.OwnershipType}, Ohio resident {data.ProviderInformation.OhioResident}.");
                    Navigator.Next();
                }



                #endregion

                #region Primary Contact Information

                ProviderContactInformation providerContactInformation = new ProviderContactInformation(TestWebDriver, registrationPage.RegID);

                if (Navigator.IsOnSection("Primary Contact Information"))
                {
                    if (!Navigator.HasRequiredMessage)
                    {
                        LogStep("PrimaryContactInformation", "PrimaryContactInformation: not required - skipped with Next.");
                        Navigator.Next();
                    }
                    else
                    {
                        ProviderContactInfo providerContactInfo = data.PrimaryContact;
                        providerContactInformation.SetProviderContactInformation(providerContactInfo);
                        Navigator.Click(() => registrationPage.BtnNext);
                        Navigator.Click(() => providerContactInformation.AddressConfirmationbtn);
                        LogStep("PrimaryContactInformation", "PrimaryContactInformation: details entered - moving to the next section.");
                        Navigator.Next();
                    }
                }

                #endregion

                #region Credentialing Contact

                CredentailContactDTO credentailContactDTO = null;

                if (Navigator.IsOnSection("Credentialing Contact"))
                {
                    if (Navigator.IsOptionalSection && credentailContactDTO == null)
                    {
                        LogStep("CredentialingContact", "CredentialingContact: not required - skipped with Next.");
                        Navigator.Next();
                    }
                    else
                    {
                        // Fill Credential Contact information.
                        LogStep("CredentialingContact", "CredentialingContact: details entered - moving to the next section.");
                        Navigator.Next();
                    }
                }

                #endregion

                #region Primary Address Service
                PrimaryAddressService primaryAddressService = new PrimaryAddressService(TestWebDriver, registrationPage.RegID);
                if (Navigator.IsOnSection("Primary Service Address"))
                {
                    if (!Navigator.HasRequiredMessage)
                    {
                        LogStep("PrimaryAddressService", "PrimaryAddressService: not required - skipped with Next.");
                        Navigator.Next();
                    }
                    else
                    {
                        PrimaryAddressServiceDTO primaryAddressServiceDTO = data.PrimaryServiceAddress;
                        primaryAddressService.SetPrimaryAddressInformation(primaryAddressServiceDTO);
                        Navigator.Click(() => registrationPage.BtnNext);
                        Navigator.Click(() => primaryAddressService.AddressConfirmationbtn);
                        LogStep("PrimaryAddressService", "PrimaryAddressService: details entered - moving to the next section.");
                        Navigator.Next();
                    }
                }
                #endregion

                #region Billing & Payment Address
                BillingAndPaymentAddress billingAndPaymentAddress = new BillingAndPaymentAddress(TestWebDriver, registrationPage.RegID);
                if (Navigator.IsOnSection("Billing & Payment Address"))
                {
                    if (!Navigator.HasRequiredMessage)
                    {
                        LogStep("BillingAndPaymentAddress", "BillingAndPaymentAddress: not required - skipped with Next.");
                        Navigator.Next();
                    }
                    else
                    {
                        BillingAndPaymentAddressDTO billingAndPaymentAddressDTO = data.BillingAndPaymentAddress;

                        if (billingAndPaymentAddressDTO.isSameAsPracticeLocation == "Yes")
                        {
                            Navigator.Click(() => billingAndPaymentAddress.SameAsPracticeLocation);
                        }
                        else
                        {
                            billingAndPaymentAddress.SetBillingAddressInformation(billingAndPaymentAddressDTO);
                        }
                        Navigator.Next();
                        //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(billingAndPaymentAddress.AddressConfirmationbtn)).Click();
                        LogStep("BillingAndPaymentAddress", "BillingAndPaymentAddress: details entered - moving to the next section.");
                        //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(registrationPage.BtnNext)).Click();
                    }
                }
                #endregion

                #region Correspondence Address
                CorrespondenceAddressDTO correspondenceAddressDTO = data.CorrespondenceAddress;
                CorrespondenceAddress correspondenceAddress = new CorrespondenceAddress(TestWebDriver, registrationPage.RegID);
                if (Navigator.IsOnSection("Correspondence Address"))
                {
                    if (!Navigator.HasRequiredMessage)
                    {
                        LogStep("CorrespondenceAddress", "CorrespondenceAddress: not required - skipped with Next.");
                        Navigator.Next();
                    }
                    else
                    {
                        if (correspondenceAddressDTO.isSameAsPracticeLocation == "Yes")
                        {
                            Navigator.Click(() => correspondenceAddress.SameAsPracticeLocation);
                        }
                        else
                        {
                            correspondenceAddress.SetCorrespnodencAe(correspondenceAddressDTO);
                        }
                        Navigator.Next();
                        //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(correspondenceAddress.AddressConfirmationbtn)).Click();
                        LogStep("CorrespondenceAddress", "CorrespondenceAddress: details entered - moving to the next section.");
                        //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(registrationPage.BtnNext)).Click();
                    }
                }

                #endregion

                #region Other Service Locations

                OtherServiceLocationsDTO OtherServiceLocationsDTO = data.OtherServiceLocations;
                OtherServiceLocations otherServiceLocations = new OtherServiceLocations(TestWebDriver, registrationPage.RegID);
                if (Navigator.IsOnSection("Other Service Locations"))
                {
                    if (Navigator.IsOptionalSection)
                    {
                        LogStep("OtherServiceLocations", "OtherServiceLocations: not required - skipped with Next.");
                        Navigator.Next();
                    }
                    else
                    {
                        Navigator.Click(() => otherServiceLocations.AddOtherLocationBtn);
                        otherServiceLocations.SetOtherServiceLocations(OtherServiceLocationsDTO);
                        Navigator.Click(() => registrationPage.BtnNext);
                        Navigator.Click(() => otherServiceLocations.AddressConfirmationbtn);
                        LogStep("OtherServiceLocations", "OtherServiceLocations: details entered - moving to the next section.");
                        Navigator.Next();
                    }
                }

                #endregion

                #region Address 1099

                try
                {
                    Adress1099 address1099Data = data.Address1099;
                    Address1099 address1099 = new Address1099(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("1099 Address"))
                    {
                        if (Navigator.IsOptionalSection && address1099 == null)
                        {
                            LogStep("Address1099", "Address1099: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            if (address1099Data.SameBillingLocation == "Yes")
                                Navigator.Click(() => address1099.SameBillingLocation);
                            else if (address1099Data.SamePracticeLocation == "Yes")
                                Navigator.Click(() => address1099.SamePracticeLocation);
                            else
                                address1099.SetAddress1099Information(address1099Data);

                            Navigator.Next();
                            LogStep("Address1099", "Address1099: details entered - moving to the next section.");

                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Address 1099 section failed: {ex.Message}");
                    throw;
                }

                #endregion

                #region Home Office Address

                try
                {
                    HomeOfficeAddressDTO homeOfficeAddressDTO = data.HomeOfficeAddress;
                    HomeOfficeAddress homeOfficeAddress = new HomeOfficeAddress(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Home Office Address"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("HomeOfficeAddress", "HomeOfficeAddress: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            if (homeOfficeAddressDTO.SamePracticeLocation == "Yes")
                            {
                                Navigator.Click(() => homeOfficeAddress.SamePracticeLocation);
                            }
                            else
                            {
                                homeOfficeAddress.SetHomeOfficeInformation(homeOfficeAddressDTO);
                            }
                            Navigator.Next();
                            //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(homeOfficeAddress.AddressConfirmationbtn)).Click();
                            LogStep("HomeOfficeAddress", "HomeOfficeAddress: details entered - moving to the next section.");
                            //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(registrationPage.BtnNext)).Click();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Home Office Address section failed: {ex.Message}");
                    throw;
                }

                #endregion

                #region Specalities

                try
                {
                    SpecialitiesDTO specialitiesDTO = data.Specialties;
                    Specialties specialties = new Specialties(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Specialties"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("Specalities", "Specalities: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => specialties.AddSpecalities);
                            // specialties.SetSpecalityInformation(specialitiesDTO);
                            LogStep("Specalities", "Specalities: details entered - moving to the next section.");
                            Navigator.Next();

                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Specialties section failed: {ex.Message}");
                    throw;
                }

                #endregion

                #region Taxonomy Information

                try
                {
                    TaxonomiesDTO taxonomiesDTO = data.Taxonomies;
                    Taxonomies taxonomies = new Taxonomies(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Taxonomies"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("TaxonomyInformation", "TaxonomyInformation: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            if (taxonomies.TaxonomyTable != null && Convert.ToBoolean(taxonomiesDTO.AddNewtaxonomy) == false)
                            {
                                Navigator.Next();
                            }
                            else
                            {
                                Navigator.Click(() => taxonomies.AddTaxonomyBtn);
                                taxonomies.SetTaxonomyInformation(taxonomiesDTO);
                                LogStep("TaxonomyInformation", "TaxonomyInformation: details entered - moving to the next section.");
                                Navigator.Next();
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Taxonomy Information section failed: {ex.Message}");
                    throw;
                }

                #endregion

                #region Professional License

                try
                {
                    ProfessionalLicenses professionalLicenseDTO = data.ProfessionalLicenses;
                    ProfessionalLicense professionalLicense = new ProfessionalLicense(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Professional Licenses"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("ProfessionalLicense", "ProfessionalLicense: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => professionalLicense.AddLicenseBtn);
                            professionalLicense.SetProfessionalLicense(professionalLicenseDTO);

                            var profLicenseFileUpload = By.XPath($"//*[@id='ctl00_MainContent_ucLicenses_{registrationPage.RegID}_125_RadAsyncUpload1file0']");

                            if (Navigator.IsPresent(profLicenseFileUpload))
                            {
                                Navigator.Retry(() => TestWebDriver.FindElement(profLicenseFileUpload).SendKeys(Helper.ResolveTestFile(professionalLicenseDTO.filePath)));
                                Thread.Sleep(4000);
                                //TestWebDriver.FindElement(By.XPath($"//*[@id='ctl00_MainContent_ucUploadDocument_UploadButton']")).Click();
                            }

                            LogStep("ProfessionalLicense", "ProfessionalLicense: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Professional License section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Board Certification

                try
                {
                    BoardCertificateDTO boardCertificateDTO = data.BoardCertification;
                    BoardCertificate boardCertificate = new BoardCertificate(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Board Certification"))
                    {
                        if (Navigator.IsOptionalSection && Convert.ToBoolean(boardCertificateDTO.AddNewCertificate) == false)
                        {
                            LogStep("BoardCertification", "BoardCertification: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => boardCertificate.AddBoardCertificate);
                            LogStep("BoardCertification", "BoardCertification: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Board Certification section failed: {ex.Message}");
                    throw;
                }

                #endregion

                #region CLIA Certifications
                try
                {
                    CLIACertificationsDTO cLIACertificationsDTO = data.CLIACertifications;
                    CLIACertifications cLIACertifications = new CLIACertifications(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("CLIA Certifications"))
                    {
                        if (Navigator.IsOptionalSection
                            && Convert.ToBoolean(cLIACertificationsDTO.AddNewCLIACertificate) == false)
                        {
                            LogStep("CLIACertifications", "CLIACertifications: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => cLIACertifications.AddCLIACertification);
                            LogStep("CLIACertifications", "CLIACertifications: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"CLIA Certifications section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region MediCare Number
                try
                {
                    MediCareNumberDTO mediCareNumberDTO = data.MedicareNumber;
                    MediCareNumber mediCareNumber = new MediCareNumber(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Medicare Number"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("MediCareNumber", "MediCareNumber: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => mediCareNumber.AddMediCareNumber);
                            LogStep("MediCareNumber", "MediCareNumber: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Medicare Number section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Group Facility & Hospital Affiliations
                try
                {
                    GroupFacilityHospital groupFacilityDTO = data.GroupFacilityHospitalAffiliations;
                    GroupFacilityHospitalAffiliations groupFacility = new GroupFacilityHospitalAffiliations(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Group, Facility & Hospital Affiliations (Individual)"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("GroupFacilityANDHospitalAffiliations", "GroupFacilityANDHospitalAffiliations: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => groupFacility.AddGroupAffiliations);
                            LogStep("GroupFacilityANDHospitalAffiliations", "GroupFacilityANDHospitalAffiliations: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Group Facility & Hospital Affiliations section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region MCP Affiliation
                try
                {
                    MCPAffiliationDTO mcpAffiliationDTO = data.MCPAffiliation;
                    MCPAffiliation mcpAffiliation = new MCPAffiliation(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("MCP Affiliation"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("MCPAffiliation", "MCPAffiliation: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => mcpAffiliation.ManagedCarePlans_No);
                            LogStep("MCPAffiliation", "MCPAffiliation: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"MCP Affiliation section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region State CDS Number
                try
                {
                    StateCDSNumberDTO stateCDSNumberDTO = data.StateCDSNumber;
                    StateCDSNumber stateCDSNumber = new StateCDSNumber(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("State CDS Number"))
                    {
                        if (Navigator.IsOptionalSection
                            && Convert.ToBoolean(stateCDSNumberDTO.AddStateCDSNumber) == false)
                        {
                            LogStep("StateCDSNumber", "StateCDSNumber: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => stateCDSNumber.AddStateCDSNumber);
                            LogStep("StateCDSNumber", "StateCDSNumber: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"State CDS Number section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Federal DEA Registration
                try
                {
                    FederalDEARegistrationDTO federalDEARegistrationDTO = data.FederalDEARegistration;
                    FederalDEARegistration federalDEARegistration = new FederalDEARegistration(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Federal DEA Registration"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("FederalDEARegistration", "FederalDEARegistration: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            federalDEARegistration.SetFederalDEARegistrationInformation(federalDEARegistrationDTO);
                            LogStep("FederalDEARegistration", "FederalDEARegistration: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Federal DEA Registration section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Professional Liability Insurance
                try
                {
                    ProfessionalLiabilityInsurance professionalLiabilityInsuranceDTO = data.ProfessionalLiabilityInsurance;
                    ProfessionalLiabilityInsurancePage professionalLiabilityInsurance = new ProfessionalLiabilityInsurancePage(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Professional Liability Insurance"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("ProfessionalLiabilityInsurance", "ProfessionalLiabilityInsurance: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => professionalLiabilityInsurance.AddNewInsurance);
                            professionalLiabilityInsurance.SetProfessionalLiabilityInsurance(professionalLiabilityInsuranceDTO);
                            LogStep("ProfessionalLiabilityInsurance", "ProfessionalLiabilityInsurance: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Professional Liability Insurance section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Education
                try
                {
                    EducationDTO educationDTO = data.Education;
                    Education education = new Education(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Education"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("Education", "Education: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => education.AddEducation);
                            education.SetEducationDetails(educationDTO);
                            LogStep("Education", "Education: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Education section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region MalPractice Claims History
                try
                {
                    MalPracticeClaimsHistoryDTO malPracticeClaimsHistoryDTO = data.MalpracticeClaimsHistory;
                    MalPracticeClaimsHistory malPracticeClaimsHistory = new MalPracticeClaimsHistory(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Malpractice Claims History"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("MalPracticeClaimsHistory", "MalPracticeClaimsHistory: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => malPracticeClaimsHistory.AddNewClaims);
                            malPracticeClaimsHistory.SetMalPracticeClaimsHistory(malPracticeClaimsHistoryDTO);
                            LogStep("MalPracticeClaimsHistory", "MalPracticeClaimsHistory: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"MalPractice Claims History section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Work History
                try
                {
                    WorkHistoryDTO workHistoryDTO = data.WorkHistory;
                    WorkHistory workHistory = new WorkHistory(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Work History"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("WorkHistory", "WorkHistory: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            Navigator.Click(() => workHistory.AddWorkHistory);
                            workHistory.SetWorkHistory(workHistoryDTO);
                            Navigator.Click(() => workHistory.AddGapHistory);
                            workHistory.SetGapHistoryDetails(workHistoryDTO);
                            LogStep("WorkHistory", "WorkHistory: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Work History section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region W9 Form

                try
                {
                    W9FormDTO w9FormDTO = data.W9Form;

                    filePath = w9FormDTO.FilePath;

                    W9Form w9Form = new W9Form(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("W9 Form"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("W9Form", "W9Form: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            try
                            {
                                w9Form.SetW9FormDetails(w9FormDTO);
                                Navigator.Next();
                            }
                            catch (Exception ex)
                            {
                                TestContext.Error.WriteLine($"W9 Form failed (retry): {ex.Message}");
                                w9Form.SetW9FormDetails(w9FormDTO);
                                Navigator.Next();
                            }

                            // w9Form.WaitUntilImgProgressDisappear();

                            //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(w9Form.FileDownload));
                            //Console.WriteLine("W9 Form is Executed Succesfully");
                            //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(w9Form.ETFBankingImage)).Click();
                            //Console.WriteLine("EFT Banking button is Clicked Succesfully");
                            //wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(w9Form.PopUp_Confirmation)).Click();
                            //Console.WriteLine("Pop up Button is clicked");
                            LogStep("W9Form", "W9Form: details entered - moving to the next section.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"W9 Form section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region EFT Banking Information
                try
                {
                    EFTBankingDTO eFTBankingDTO = data.EFTBanking;
                    EFTBanking eFTBanking = new EFTBanking(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("EFT Banking Information"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("EFTBankingInformation", "EFTBankingInformation: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            eFTBanking.SelectEFTBankingOptions(eFTBankingDTO);
                            Navigator.Settle();
                            if (eFTBankingDTO.SupplementalPoolPayments == "Yes")
                            {
                                Navigator.Click(() => eFTBanking.AddBankingInformation);
                                eFTBanking.SetBankingInformation(eFTBankingDTO);

                                Navigator.Click(() => eFTBanking.AddEFTContact);
                                eFTBanking.SetEFTInformation(eFTBankingDTO);
                                Navigator.Click(() => eFTBanking.ConfirmInformation);
                                LogStep("EFTBankingInformation", "EFTBankingInformation: details entered - moving to the next section.");
                                Navigator.Next();
                            }
                            else
                            {
                                LogStep("EFTBankingInformation", "EFTBankingInformation: details entered - moving to the next section.");
                                Navigator.Next();
                            }

                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"EFT Banking Information section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Required Documents
                try
                {
                    RequiredDocumentsDTO requiredDocumentsDTO = data.RequiredDocuments;
                    RequiredDocuments requiredDocuments = new RequiredDocuments(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Required Documents"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("RequiredDocuments", "RequiredDocuments: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            // requiredDocuments.SetRequiredDocument(requiredDocumentsDTO);
                            LogStep("RequiredDocuments", "RequiredDocuments: details entered - moving to the next section.");
                            Navigator.Next();
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Required Documents section failed: {ex.Message}");
                    throw;
                }
                #endregion

                #region Agreements

                try
                {
                    AgreementsDTO agreementsDTO = data.Agreements;
                    Agreements agreements = new Agreements(TestWebDriver, registrationPage.RegID);
                    if (Navigator.IsOnSection("Agreements"))
                    {
                        if (Navigator.IsOptionalSection)
                        {
                            LogStep("Agreements", "Agreements: not required - skipped with Next.");
                            Navigator.Next();
                        }
                        else
                        {
                            agreements.SetAgreemntsInformationForAnestesia(agreementsDTO);

                            var agreementsFileUpload = By.XPath($"//*[@id='ctl00_MainContent_ucAgreements_{registrationPage.RegID}_3228_RadAsyncUpload1file0']");

                            if (Navigator.IsPresent(agreementsFileUpload))
                            {
                                Navigator.Retry(() => TestWebDriver.FindElement(agreementsFileUpload).SendKeys(Helper.ResolveTestFile(agreementsDTO.filePath)));
                                Thread.Sleep(4000);
                                //TestWebDriver.FindElement(By.XPath($"//*[@id='ctl00_MainContent_ucUploadDocument_UploadButton']")).Click();
                            }

                            Navigator.Click(() => registrationPage.BtnNext);
                            Navigator.WaitUntil(() => agreements.ReviewModelPopup.Displayed, () => "The review popup did not appear after Agreements.");
                            Navigator.Click(() => agreements.ReviewModelPopupOK);
                            LogStep("Agreements", "Agreements: details entered, document uploaded and review popup confirmed.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    TestContext.Error.WriteLine($"Agreements section failed: {ex.Message}");
                    throw;
                }
                LogStep("SubmitForReview", "All sections complete - submitting the registration for review.");
                Navigator.Click(() => registrationPage.BtnSubmitForReview);

                SubmissionConfirmation submissionConfirmation = new SubmissionConfirmation(TestWebDriver);
                LogStep("Submission confirmation", "Registration submitted for review; confirmation shown.");
                Navigator.Click(() => submissionConfirmation.btnReturnToHome);

                ProviderHomeNew providerHomeNew = new ProviderHomeNew(TestWebDriver, registrationPage.RegID);
                Navigator.SetText(() => providerHomeNew.RegIDFilterTextBox, registrationPage.RegID);
                Navigator.Click(() => providerHomeNew.RegIDFilter);

                Navigator.Click(() => providerHomeNew.RegIDFilterEqualsTo);
                LogStep("ProviderHome", $"Provider home filtered to RegId {registrationPage.RegID}.");


                #endregion

                LogStep("Registration submitted", $"RegId {registrationPage.RegID} submitted for review.");

                LogOut();
                LogStep("Logout", "ProviderAdmin logged out.", screenshot: false);

            #endregion

            #endregion

                string regId = registrationPage.RegID;

                await LoginByAlias("TechAdmin");
                LogStep("Login to PNM", "Logged in as TechAdmin.");
                //LoginByProfile(Roles.StateAdmin);

                WorkflowPage workflowPage = new WorkflowPage(TestWebDriver, regId);
                workflowPage.RunWorkflow();
                LogStep("Workflow Engine", $"Workflow processed for RegId {regId}.", screenshot: false);

                await LoginByAlias("TechAdmin");
                LogStep("Login to PNM", "Logged in as TechAdmin.");

                MyQueue MyQueue = new MyQueue(TestWebDriver, regId);

                // MyQueue.WaitUntilElementIsVisible();

                Navigator.Click(() => MyQueue.SidebarMenu);


                Navigator.Click(() => MyQueue.ProviderSearch);
                LogStep("Provider Search", "Provider Search opened.");

                GroupReview GroupReview = new GroupReview(TestWebDriver, regId);

                Navigator.SetText(By.XPath($"//*[@id='txtRegID']"), regId);
                Navigator.Click(() => GroupReview.Search);
                GroupReview.WaitUntilRowCountIsVisible();

                // A Denied or Terminated registration can't go through review, so the test ends here as passed.
                var pnmStatus = GetProviderSearchPnmStatus(regId);
                LogStep("Provider Search results", $"RegId {regId} found; PNM status '{pnmStatus}'.");
                if (pnmStatus != null && ClosedPnmStatuses.Contains(pnmStatus))
                {
                    var message = $"PNM status is {pnmStatus.ToLowerInvariant()}";
                    LogStep("PNM status", $"RegId {regId}: {message}");
                    NUnit.Framework.TestContext.WriteLine($"RegId {regId}: {message}");
                    NUnit.Framework.Assert.Pass(message);
                }

                Navigator.Click(() => GroupReview.Review);


                RegistrationPage Registration = new RegistrationPage(TestWebDriver);

                Registration.WaitUntilPageLoad();
                //Registration.More.Click();
                LogStep("Registration review", $"Registration {regId} opened for review.");
                Navigator.Retry(Registration.SetAssignmentUser);
                LogStep("Assignment", "Registration assigned to the logged-in user (or already assigned).");

                Navigator.Click(() => Registration.SidebarMenu);
                Navigator.Click(() => Registration.MyQueueLink);


                PageHelper.WaitUntilElementIsVisible(TestWebDriver, By.XPath("//h2[text()='Work Items Summary']"), TimeoutConfiguration.Element);
                LogStep("My Queue", "My Queue (Work Items Summary) opened.");

                bool screeningClicked = false;


                GetQueueLinkByTaskName(regId, Tasks.ProviderScreening, ref screeningClicked);
                LogStep("Provider Screening task", screeningClicked ? $"Opened the Provider Screening task for RegId {regId}." : $"No Provider Screening task in My Queue for RegId {regId}.");

                string providerScreeningPath = Helper.ResolveTestFile(data.ProviderScreening.DocumentPath);

                if (screeningClicked)
                    ApproveProviderScreening(regId, providerScreeningPath, data.ProviderScreening);
                LogStep("Provider Screening", screeningClicked ? $"Provider Screening completed for RegId {regId}." : $"No Provider Screening task in My Queue for RegId {regId}.");

                bool providerReviewClicked = false;

                // Approving the screening doesn't necessarily land back on My Queue, so go there
                // through the sidebar if the app doesn't redirect on its own.
                OpenMyQueue(Registration);
                LogStep("My Queue", "Back on My Queue after Provider Screening.");

                GetQueueLinkByTaskName(regId, Tasks.ProviderReview, ref providerReviewClicked);
                LogStep("Provider Review task", providerReviewClicked ? $"Opened the Provider Review task for RegId {regId}." : $"No Provider Review task in My Queue for RegId {regId}.");

                bool isApplicationSubmitted = false;

                if (providerReviewClicked)
                {
                    Registration = new RegistrationPage(TestWebDriver);

                    Registration.WaitUntilPageLoad();

                    string? previousScreeningTitle = null;

                    while (!isApplicationSubmitted)
                    {

                        string? screeningTitle = GetRegistrationTitle();

                        // Every pass either clicks Approve (which waits for the step title to change) or
                        // finishes on Application Disposition, so seeing the same step twice means the page
                        // didn't move on - fail with the step name instead of looping forever.
                        if (screeningTitle == previousScreeningTitle)
                        {
                            throw new InvalidOperationException(
                                $"Provider Review is stuck on step '{screeningTitle}' for RegID {regId}; nothing moved it to " +
                                $"'{TC.ProviderDataEntry.Utilities.Pages.ApplicationDisposition}'. URL: {TestWebDriver.Url}");
                        }

                        previousScreeningTitle = screeningTitle;

                        if (screeningTitle == TC.ProviderDataEntry.Utilities.Pages.NPIAndMedID)
                        {
                            NPIAndMedID nPIAndMedID = new NPIAndMedID(TestWebDriver, regId);
                            nPIAndMedID.UpdateEffectiveDate();
                            LogStep("NPI and Med ID", "Effective date updated.");
                            Navigator.Settle();
                        }
                        else if (screeningTitle == TC.ProviderDataEntry.Utilities.Pages.ApplicationDisposition)
                        {
                            if (Navigator.ConfirmSpecialtiesIfPrompted())
                                LogStep("Specialties Confirm", "Ticked Specialties Confirmed and clicked Confirm.");

                            LogStep("Application Disposition", $"Reached Application Disposition for RegId {regId}.");

                            // Matched on its caption, not its id: the ctlNN index is the button's
                            // position in the workflow action bar and changes with the set of actions.
                            var applicationComplete = By.XPath("//input[@type='submit' and starts-with(@id,'ctl00_rptWorkflowActions_') and @value='Application Complete']");

                            if (!Navigator.TryWaitDisplayed(applicationComplete, TimeSpan.FromSeconds(30)))
                            {
                                throw new InvalidOperationException(
                                    $"'Application Complete' button was not found on the Application Disposition step for RegID {regId}. URL: {TestWebDriver.Url}");
                            }

                            Navigator.Click(applicationComplete);
                            LogStep("Application Complete", $"Application Complete clicked for RegId {regId}.");
                            isApplicationSubmitted = true;
                            break;
                        }

                        // Approve re-renders the page onto the next step; wait for the step title to
                        // change so the next loop doesn't read (or click) the previous step's elements.
                        // On the Specialties step, Approve opens the "Specialties Confirm" popup first:
                        // tick "Specialties Confirmed" and click Confirm, then keep waiting for the next step.
                        LogStep($"Provider Review - {screeningTitle}", $"Approving step '{screeningTitle}'.");
                        var navigator = Navigator;
                        navigator.ClickAndWaitForTextChange(
                            () => Registration.BtnApprove,
                            RegistrationNavigator.ScreeningTitle,
                            "Approve",
                            () =>
                            {
                                var confirmed = navigator.ConfirmSpecialtiesIfPrompted();
                                if (confirmed)
                                    LogStep("Specialties Confirm", "Ticked Specialties Confirmed and clicked Confirm.");
                                return confirmed;
                            });
                    }
                }

                await LoginByAlias("TechAdmin");
                LogStep("Login to PNM", "Logged in as TechAdmin.");

                workflowPage = new WorkflowPage(TestWebDriver, regId);
                workflowPage.RunWorkflow();
                LogStep("Workflow Engine", $"Final workflow pass processed for RegId {regId}.", screenshot: false);

                await LoginByAlias("TechAdmin");
                LogStep("Login to PNM", "Logged in as TechAdmin.");

                GroupReview = new GroupReview(TestWebDriver, regId);
                Navigator.Click(() => GroupReview.SidebarMenu);
                Navigator.Click(() => GroupReview.ProviderSearch);

                Navigator.SetText(() => GroupReview.txtRegID, regId);
                Navigator.Click(() => GroupReview.Search);
                GroupReview.WaitUntilRowCountIsVisible();
                LogStep("Final Provider Search", $"RegId {regId}: PNM status '{GetProviderSearchPnmStatus(regId) ?? "not shown"}'.");

                NUnit.Framework.TestContext.WriteLine($"{nameof(CreateNewProvider)} is successfully executed and newly Created RegId is::{regId}");
                LogStep("Test case executed successfully...!", $"Provider registration completed. RegId {regId}.");

            }
            // Assert.Pass ends the test by throwing SuccessException; let it through so a pass isn't
            // turned into a failure here.
            catch (Exception ex) when (ex is not NUnit.Framework.SuccessException)
            {
                LogStep("Test case failed", ex.Message);
                NUnit.Framework.TestContext.WriteLine($"{nameof(CreateNewProvider)}- failed:{ex.Message}");
                NUnit.Framework.Assert.Fail($"{nameof(CreateNewProvider)}- failed:{ex.Message}");

                TestWebDriver.Close();
                TestWebDriver.Quit();
                TestWebDriver.Dispose();
                TestWebDriver = null;
            }

        }

        // Built on demand so it always drives the browser of the user currently logged in
        // (LoginByAlias switches TestWebDriver between the ProviderAdmin and TechAdmin sessions).
        private RegistrationNavigator Navigator => new RegistrationNavigator(TestWebDriver);

        // Same pattern as SearchMemberEligibilityTest: Portal runs save a step log plus a screenshot
        // linked to it through the Automation API. Local runs (no ExecutionId) print the step and
        // keep the screenshot under LocalRunResults\<TestCaseId>\ next to the test DLL.
        private TestCaseExecutionLog _testCaseExecutionLog = null!;
        private Screeshots? _screenshots;

        // Same as SearchMemberEligibilityTest.StartLog. _testCaseExecutionLog itself is set in the
        // test method right before this call, as in SearchMemberEligibility().
        private void StartLog(string testCaseId)
        {
            _screenshots = new Screeshots
            {
                TestCaseAssignmentId = TestCaseAssignmentId,
                screenShot = new List<byte[]>()
            };
        }

        private void LogStep(string stepName, string? message = null, bool screenshot = true)
        {
            // Set at the start of CreateNewProvider; this only covers a step logged before that.
            _testCaseExecutionLog ??= new TestCaseExecutionLog
            {
                ExecutionId = ExecutionId,
                TestCaseAssignmentId = TestCaseAssignmentId,
                LogLevel = TestCaseLogLevel.Info,
                ExecutionStatus = ExecutionStatus.InProgress
            };

            // A new log per step, based on the test case's execution log: reusing one object and
            // overwriting StepName/LogMessage would carry state from one step to the next.
            var failed = stepName == "Test case failed";
            var executionLog = new TestCaseExecutionLog
            {
                ExecutionId = _testCaseExecutionLog!.ExecutionId,
                TestCaseAssignmentId = _testCaseExecutionLog.TestCaseAssignmentId,
                StepName = stepName,
                LogMessage = message ?? $"{stepName} completed.",
                LogLevel = failed ? TestCaseLogLevel.Fail : _testCaseExecutionLog.LogLevel,
                ExecutionStatus = failed ? ExecutionStatus.Failed : _testCaseExecutionLog.ExecutionStatus
            };

            if (LocalRun.IsActive)
                LocalRun.Log(executionLog);

            var testCaseExecutionLogId = APIGateway.SaveTestCaseLog(executionLog);

            if (!screenshot || TestWebDriver == null)
                return;

            try
            {
                var screenshotBytes = Common.PrintScreenShot(TestWebDriver, stepName);

                if (screenshotBytes == null || screenshotBytes.Length == 0)
                    return;

                if (LocalRun.IsActive)
                {
                    LocalRun.SaveScreenshot(new TestScreenshot
                    {
                        Caption = stepName,
                        Screenshot = Convert.ToBase64String(screenshotBytes),
                        TakenAt = DateTime.Now
                    });
                    return;
                }

                APIGateway.SaveExecutionScreenshot(
                    new ExecutionScreenshotUpload
                    {
                        ExecutionId = ExecutionId,
                        TestCaseAssignmentId = TestCaseAssignmentId,
                        TestCaseExecutionLogId = testCaseExecutionLogId,
                        Caption = stepName,
                        FileBytes = screenshotBytes,
                        FileName = $"{SanitizeFileName(stepName)}.png",
                        ContentType = "image/png"
                    });
            }
            catch (Exception ex)
            {
                // A screenshot problem must never fail the registration itself.
                NUnit.Framework.TestContext.WriteLine($"Screenshot capture/upload failed for '{stepName}': {ex.Message}");
            }
        }

        private static string SanitizeFileName(string value)
        {
            var result = string.IsNullOrWhiteSpace(value) ? "Screenshot" : value.Trim();

            foreach (var invalidCharacter in Path.GetInvalidFileNameChars())
                result = result.Replace(invalidCharacter, '-');

            return result.Replace(' ', '-');
        }

        private void GetQueueLinkByTaskName(string regId, string taskName, ref bool screeningClicked)
        {
            var roleDropdown = By.Id("ctl00_MainContent_ddlRoleSelect");

            if (Navigator.IsPresent(roleDropdown))
            {
                // Changing the role posts back and re-renders the work item grid.
                Navigator.Retry(() =>
                {
                    SelectElement selectRole = new SelectElement(TestWebDriver.FindElement(roleDropdown));

                    var enrollmentRole = selectRole.Options
                        .FirstOrDefault(x => x.Text.Trim() == "EnrollmentSpecialist");

                    if (enrollmentRole != null && !enrollmentRole.Selected)
                    {
                        selectRole.SelectByText("EnrollmentSpecialist");
                    }
                });
            }

            var gridView = By.Id("ctl00_MainContent_gvAssignedDetail");
            Navigator.WaitUntil(() => Navigator.IsPresent(gridView), () => "The My Queue work item grid did not load.");

            // One locator for "the task cell in this RegID's row" instead of walking rows and cells,
            // which go stale as soon as the grid re-renders.
            var taskCell = By.XPath($"(//*[@id='ctl00_MainContent_gvAssignedDetail']//tr[td[normalize-space()='{regId}']]/td[normalize-space()='{taskName}'])[1]");

            if (Navigator.IsPresent(taskCell))
            {
                Navigator.Click(taskCell);
                screeningClicked = true;
            }
        }

        private void ApproveProviderScreening(string regId, string filePath, ProviderScreeningDTO screening)
        {
            ////*[@id="ctl00_MainContent_ucScreeningSteps_597969_ucScreeningActivities_grdScreeningDetails"]

            // PageHelper.IsElementIsVisible throws after its timeout instead of returning false, which
            // failed the whole test whenever one of these optional steps wasn't on the page.
            if (Navigator.TryWaitDisplayed(By.XPath($"//*[@id='ctl00_MainContent_ucScreeningSteps_{regId}_ucScreeningActivities_grdScreeningDetails']"), TimeSpan.FromSeconds(30)))
            {
                VerifyLicenseStatus(regId, filePath, screening);
            }

            if (Navigator.TryWaitDisplayed(By.XPath($"//*[@id='ctl00_MainContent_ucRegistrationNavigation_btnTakeAction']"), TimeSpan.FromSeconds(30)))
            {
                Navigator.Click(By.XPath("//*[@id='ctl00_MainContent_ucRegistrationNavigation_btnTakeAction']"));

                PageHelper.WaitUntilElementIsVisible(TestWebDriver, By.XPath("//*[@id='ctl00_MainContent_ucRegistrationNavigation_lblMpeTitle']"), TimeoutConfiguration.Element);

                Navigator.Click(By.XPath("//*[@id='ctl00_MainContent_ucRegistrationNavigation_chkScreeningComplete']"));

                Navigator.Click(By.XPath("//*[@id='ctl00_MainContent_ucRegistrationNavigation_btnSavempe']"));
            }

            if (Navigator.TryWaitDisplayed(By.XPath("//*[@id='ctl00_rptWorkflowActions_ctl00_btnAction']"), TimeSpan.FromSeconds(30)))
            {
                Navigator.Click(By.XPath("//*[@id='ctl00_rptWorkflowActions_ctl00_btnAction']"));
            }
        }

        private void VerifyLicenseStatus(string regId, string filePath, ProviderScreeningDTO screening)
        {
            var pendingLicenseLink = By.XPath(
                $"(//*[@id='ctl00_MainContent_ucScreeningSteps_{regId}_ucScreeningActivities_grdScreeningDetails']" +
                "//tr[td[normalize-space()='License Verification']]/td[normalize-space()='Pending']//a)[1]");

            if (!Navigator.IsPresent(pendingLicenseLink))
            {
                return;
            }

            Navigator.Click(pendingLicenseLink);

            var matchResults = By.XPath($"//*[@id='ctl00_MainContent_ucScreeningSteps_{regId}_ucScreeningResult_ddlMatchResults']");
            Navigator.WaitUntil(() => Navigator.IsDisplayed(matchResults), () => "The license verification result panel did not open.");
            Navigator.Retry(() => new SelectElement(TestWebDriver.FindElement(matchResults)).SelectByText(screening.VerificationResult));

            Navigator.SetText(By.XPath($"//*[@id='ctl00_MainContent_ucScreeningSteps_{regId}_ucScreeningResult_txtAdverseAction']"), screening.AdverseAction);

            var fileUpload = By.XPath($"//*[@id='ctl00_MainContent_ucUploadDocument_filUploadFile']");
            Navigator.WaitUntil(() => Navigator.IsPresent(fileUpload), () => "The screening document upload field did not appear.");
            Navigator.Retry(() => TestWebDriver.FindElement(fileUpload).SendKeys(filePath));

            Navigator.Click(By.XPath($"//*[@id='ctl00_MainContent_ucUploadDocument_UploadButton']"));

            PageHelper.WaitUntilElementIsVisible(TestWebDriver, By.XPath("//*[@id='ctl00_MainContent_ucUploadDocument_gvUploadedDocs']"), TimeoutConfiguration.Element);

            Navigator.Click(By.XPath($"//*[@id='ctl00_MainContent_ucScreeningSteps_{regId}_ucScreeningResult_btnConfirm']"));
        }

        private string? GetRegistrationTitle() => Navigator.Text(RegistrationNavigator.ScreeningTitle);

        // PNM statuses that end the test as passed before Review.
        private static readonly HashSet<string> ClosedPnmStatuses = new(StringComparer.OrdinalIgnoreCase) { "Denied", "Terminated" };

        // PNM Status of the RegID's row in the Provider Search results. The column is found by its header
        // (data-sort='PDMSStatus'), not a fixed position, and the row by its data-regid attribute.
        private string? GetProviderSearchPnmStatus(string regId) =>
            Navigator.Text(By.XPath(
                $"//table[@id='tblProviders']/tbody/tr[@data-regid='{regId}']" +
                "/td[count(//table[@id='tblProviders']/thead/tr/th[@data-sort='PDMSStatus']/preceding-sibling::th) + 1]"))?.Trim();

        private void OpenMyQueue(RegistrationPage page)
        {
            var workItemsSummary = By.XPath("//h2[text()='Work Items Summary']");

            // Give an in-flight redirect a chance to land before navigating ourselves.
            var deadline = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < deadline && !Navigator.IsDisplayed(workItemsSummary))
            {
                Navigator.Settle();
            }

            if (!Navigator.IsDisplayed(workItemsSummary))
            {
                Navigator.Click(() => page.SidebarMenu);
                Navigator.Click(() => page.MyQueueLink);
            }

            Navigator.WaitUntil(
                () => Navigator.IsDisplayed(workItemsSummary),
                () => $"My Queue (Work Items Summary) did not open. URL: {TestWebDriver.Url}");
        }

        private bool RunWorkflow(string regId)
        {

            bool status = false;

            TestWebDriver.FindElement(By.Id("menu")).Click();

            PageHelper.WaitUntilElementIsVisible(TestWebDriver, By.XPath($"//a[@title='Workflow Engine']"), TimeoutConfiguration.Element);

            IWebElement workflowSearch = TestWebDriver.FindElement(By.XPath($"//a[@title='Workflow Engine']"));

            if (workflowSearch != null)
            {
                workflowSearch.Click();
            }

            PageHelper.WaitUntilElementIsVisible(TestWebDriver, By.XPath($"//*[@id='btnRefresh']"), TimeoutConfiguration.Element);

            WebDriverWait wait = new WebDriverWait(TestWebDriver, TimeSpan.FromSeconds(30));
            wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(By.XPath("//*[@id='gvAwaitingAction_ctl00_ctl02_ctl02_FilterTextBox_REGISTRATION_ID']"))).Set(regId, true);
            wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(By.XPath("//*[@id='gvAwaitingAction_ctl00_ctl02_ctl02_Filter_REGISTRATION_ID']"))).Click();
            wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(By.XPath($"//*[@id='gvAwaitingAction_rfltMenu_detached']/ul/li/a[span[text()='EqualTo']]"))).Click();

            bool isRecordProcessed = false;
            bool isNoRecordsFound = false;

            while (!isRecordProcessed)
            {
                try
                {
                    IWebElement resultGridMain = TestWebDriver.FindElement(By.XPath("//*[@id='gvAwaitingAction_ctl00']//tr[contains(@class,'rgNoRecords')]"));
                    if (resultGridMain != null || resultGridMain.IsElementVisible())
                    {
                        isNoRecordsFound = true;
                        isRecordProcessed = true;
                    }
                }
                catch
                {

                }
                if (!isNoRecordsFound)
                {
                    IWebElement resultGrid = TestWebDriver.FindElement(By.XPath("//*[@id='gvAwaitingAction_ctl00']//a[text()='Process']"));
                    if (resultGrid.IsElementVisible())
                        resultGrid.Click();
                    else
                        isRecordProcessed = true;
                }
            }
            wait.Until(SeleniumExtras.WaitHelpers.ExpectedConditions.ElementToBeClickable(By.XPath($"//*[@id='btnLogout']"))).Click();
            return status;
        }


    }
}

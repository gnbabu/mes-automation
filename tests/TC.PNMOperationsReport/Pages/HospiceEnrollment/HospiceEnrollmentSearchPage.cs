using OpenQA.Selenium;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using BasePageHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.HospiceEnrollment.Pages
{
    // Every locator on this page was confirmed against the real application via a recorded
    // session (ohpnm-e2e_omes_maximus_2026-12-23_21-45-55.spec.js). Unlike Claims Search, this
    // page's controls DO use the full "ctl00_MainContent_HospiceEnrollSearch_..." prefix.
    //
    // The detail panel that opens after clicking a grid row's tracking-number link reuses the
    // clicked row's index in its own control ids (e.g. "..._ctl02_uc3HospiceBenefitPeriod_..."
    // when the first data row was clicked) - so everything inside the detail panel / Check
    // Eligibility popup is located by id-*contains* matching rather than an exact id.
    public class HospiceEnrollmentSearchPage : BasePage
    {
        IWebDriver webDriver;

        public HospiceEnrollmentSearchPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
        }

        private static readonly By TrackingNumberBy = By.Id("ctl00_MainContent_HospiceEnrollSearch_txtHTrackingNumber");
        private static readonly By SearchBy = By.Id("ctl00_MainContent_HospiceEnrollSearch_btnSearch");
        private static readonly By MessageBy = By.Id("ctl00_MainContent_HospiceEnrollSearch_lblMessage");

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, TrackingNumberBy, TimeoutConfiguration.Element);
        }

        public IWebElement TxtHospiceTrackingNumber =>
            webDriver.CreateSmartElement(TrackingNumberBy).Element;

        public IWebElement BtnSearch =>
            webDriver.CreateSmartElement(SearchBy).Element;

        public bool HasNoMatches() =>
            webDriver.FindElements(MessageBy).Any(e => e.Displayed && e.Text.Contains("No Matches Found", StringComparison.OrdinalIgnoreCase));

        // Results-grid tracking-number links render as
        // "ctl00_MainContent_HospiceEnrollSearch_gvHospice_ctlXX_lnkBtnHosNo" where ctlXX is
        // row-specific - matching on the link's own text (the tracking number) sidesteps that.
        public IWebElement? TrackingNumberLink(string trackingNumber) =>
            webDriver.FindElements(By.XPath($"//a[contains(@id,'lnkBtnHosNo') and normalize-space()='{trackingNumber}']")).FirstOrDefault(e => e.Displayed);

        public bool HasResultRow(string trackingNumber) => TrackingNumberLink(trackingNumber) != null;

        public void OpenEnrollment(string trackingNumber)
        {
            var link = TrackingNumberLink(trackingNumber)
                ?? throw new NoSuchElementException($"Hospice Tracking Number link '{trackingNumber}' was not found in the results grid.");
            link.Click();
        }

        // ---- Hospice Benefit Period detail panel / Check Eligibility popup ----
        // All of these ids embed the clicked grid row's index ("..._ctl02_uc3HospiceBenefitPeriod_..."),
        // so they're matched by partial id.

        public IWebElement? BtnCheckEligibility =>
            webDriver.FindElements(By.XPath("//input[contains(@id,'uc3HospiceBenefitPeriod') and contains(@id,'btnCheckEligibility')]")).FirstOrDefault(e => e.Displayed);

        public IWebElement? TxtFromDos =>
            webDriver.FindElements(By.XPath("//input[contains(@id,'uc3HospiceBenefitPeriod') and contains(@id,'txtFromDos')]")).FirstOrDefault(e => e.Displayed);

        public IWebElement? TxtToDos =>
            webDriver.FindElements(By.XPath("//input[contains(@id,'uc3HospiceBenefitPeriod') and contains(@id,'txtToDos')]")).FirstOrDefault(e => e.Displayed);

        public IWebElement? BtnPopupSearch =>
            webDriver.FindElements(By.XPath("//input[contains(@id,'uc3HospiceBenefitPeriod') and contains(@id,'ctl00_btnSearch')]")).FirstOrDefault(e => e.Displayed);

        public IWebElement? BtnClosePopup =>
            webDriver.FindElements(By.XPath("//input[contains(@id,'uc3HospiceBenefitPeriod') and contains(@id,'btnCloseCH')]")).FirstOrDefault(e => e.Displayed);

        // The pass criterion. Note the "#recipientinfo" element itself is NOT usable for
        // this - confirmed by a live before/after capture that it is only the accordion's
        // section header, rendered (visible) before Search is ever clicked, so its mere
        // presence would be a false-positive "pass". The real signal: the RECIPIENT
        // INFORMATION panel ("..._pnlRecipientInfo") contains readonly inputs
        // (txtRecinfoMedicaidbillNumber / txtLast / txtFirstName / txtDOB / ...) that are
        // rendered with NO value before the search, and are populated with the recipient's
        // actual data only once the popup's Search returns eligibility results (confirmed
        // live: pre-search inputs have no value attribute at all; post-search they render
        // e.g. MBN "015005856802", Last "NEHUS", First "SONYA", DOB "03/04/1962").
        private string RecipientFieldValue(string idContains)
        {
            var input = webDriver.FindElements(By.XPath(
                    "//div[contains(@id,'pnlRecipientInfo')]//input[contains(@id,'" + idContains + "')]"))
                .FirstOrDefault();
            return input?.GetAttribute("value")?.Trim() ?? "";
        }

        public string RecipientMedicaidBillingNumber => RecipientFieldValue("txtRecinfoMedicaidbillNumber");
        public string RecipientLastName => RecipientFieldValue("txtLast");
        public string RecipientFirstName => RecipientFieldValue("txtFirstName");
        public string RecipientDateOfBirth => RecipientFieldValue("txtDOB");

        public bool IsRecipientInfoAvailable() =>
            RecipientMedicaidBillingNumber.Length > 0
            && RecipientLastName.Length > 0
            && RecipientFirstName.Length > 0;

        public string RecipientInfoSummary() =>
            $"MBN={RecipientMedicaidBillingNumber}, Name={RecipientFirstName} {RecipientLastName}, DOB={RecipientDateOfBirth}";
    }
}

using OpenQA.Selenium;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using TestDataModels;

namespace TC.HospiceEnrollment.Pages
{
    public enum HospiceSearchOutcome { Found, NoMatches, Timeout }

    public class HospiceSearchResult
    {
        public HospiceSearchOutcome Outcome { get; init; }
    }

    public class EligibilityCheckResult
    {
        public bool RecipientInfoAvailable { get; init; }
        public string RecipientSummary { get; init; } = "";
        public string PopupText { get; init; } = "";
    }

    public class HospiceEnrollmentSteps
    {
        private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public HospiceEnrollmentSteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public HospiceEnrollmentSearchPage Page => new(_driver);

        public void OpenHospiceSearch(string providerMedicaidId)
        {
            _driver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
            _driver.CreateSmartElement(By.XPath("//a[normalize-space()='Self Service']")).Element.Click();

            var providerPage = new FinancialProviderInformationPage(_driver);
            providerPage.WaitUntilElementIsVisible();
            providerPage.TxtMedicaid.Set(providerMedicaidId);
            providerPage.LnkBtnHospice.Click();

            Page.WaitUntilElementIsVisible();
        }

        public HospiceSearchResult SearchByTrackingNumber(string trackingNumber)
        {
            var page = Page;
            page.TxtHospiceTrackingNumber.Clear();
            page.TxtHospiceTrackingNumber.SendKeys(trackingNumber);
            page.BtnSearch.Click();

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                if (page.HasResultRow(trackingNumber))
                    return new HospiceSearchResult { Outcome = HospiceSearchOutcome.Found };
                if (page.HasNoMatches())
                    return new HospiceSearchResult { Outcome = HospiceSearchOutcome.NoMatches };
                Thread.Sleep(500);
            }
            return new HospiceSearchResult { Outcome = HospiceSearchOutcome.Timeout };
        }

        // Clicks the tracking-number link in the results grid (confirmed from the recording,
        // Step 36) and waits for the enrollment detail panel's Hospice Benefit Period
        // section to render its Check Eligibility button.
        public bool OpenEnrollmentRecord(string trackingNumber)
        {
            var page = Page;
            page.OpenEnrollment(trackingNumber);

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                if (page.BtnCheckEligibility != null)
                    return true;
                Thread.Sleep(500);
            }
            return false;
        }

        // Opens the Check Eligibility popup, enters the DOS window and clicks its Search
        // button (confirmed from the recording, Steps 70/77/81/82), then waits for the
        // "RECIPIENT INFORMATION" content - the pass criterion. The popup fields are plain
        // text inputs; the recording's many calendar-widget clicks were exploratory noise
        // and the typed value is what the search actually uses.
        public EligibilityCheckResult CheckEligibility(HospiceScenario scenario)
        {
            var page = Page;
            page.BtnCheckEligibility?.Click();

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                if (page.TxtFromDos != null && page.TxtToDos != null && page.BtnPopupSearch != null)
                    break;
                Thread.Sleep(500);
            }

            var fromDos = page.TxtFromDos
                ?? throw new NoSuchElementException("The Check Eligibility popup's From DOS field did not appear.");
            var toDos = page.TxtToDos!;
            var popupSearch = page.BtnPopupSearch!;

            // Verified live before writing this check: the recipient panel's inputs are
            // present but completely value-less before the search, so polling for their
            // values afterward cannot pass trivially.
            fromDos.Clear();
            fromDos.SendKeys(scenario.FromDos);
            fromDos.SendKeys(Keys.Tab);
            toDos.Clear();
            toDos.SendKeys(scenario.ToDos);
            toDos.SendKeys(Keys.Tab);

            popupSearch.Click();

            end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                if (page.IsRecipientInfoAvailable())
                    return new EligibilityCheckResult { RecipientInfoAvailable = true, RecipientSummary = page.RecipientInfoSummary() };
                Thread.Sleep(500);
            }

            var popupText = ((IJavaScriptExecutor)_driver).ExecuteScript("return document.body.innerText;") as string ?? "";
            return new EligibilityCheckResult { RecipientInfoAvailable = false, RecipientSummary = page.RecipientInfoSummary(), PopupText = popupText };
        }

        public void CloseEligibilityPopup()
        {
            try
            {
                Page.BtnClosePopup?.Click();
            }
            catch
            {
                // Best-effort cleanup only - the assertion has already been made by this point.
            }
        }
    }
}

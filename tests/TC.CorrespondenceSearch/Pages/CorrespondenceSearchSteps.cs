using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using TestDataModels;

namespace TC.CorrespondenceSearch.Pages
{
    public enum CorrespondenceSearchOutcome { Found, NoResults, Timeout }

    public class CorrespondenceSearchSteps
    {
        private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public CorrespondenceSearchSteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public CorrespondenceSearchPage Page => new(_driver);

        // Reaches Correspondence Search via the already-proven Remittance Advice entry
        // point (Self Service -> FinancialProviderInformationPage -> lnkBtnRemittance),
        // then clicks "Correspondence" in that page's own feature icon bar - matching the
        // real recorded navigation (ohpnm-e2e_omes_maximus_Correspondence_Search.spec.js).
        public void OpenCorrespondenceSearch(string providerMedicaidId)
        {
            _driver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
            _driver.CreateSmartElement(By.XPath("//a[normalize-space()='Self Service']")).Element.Click();

            var providerPage = new FinancialProviderInformationPage(_driver);
            providerPage.WaitUntilElementIsVisible();
            providerPage.TxtMedicaid.Set(providerMedicaidId);
            providerPage.LnkBtnRemittance.Click();

            var wait = new WebDriverWait(_driver, SearchTimeout);
            var correspondenceIcon = wait.Until(d =>
            {
                var element = d.FindElements(By.XPath("//span[normalize-space()='Correspondence']")).FirstOrDefault();
                return element != null && element.Displayed && element.Enabled ? element : null;
            });
            correspondenceIcon!.Click();

            Page.WaitUntilElementIsVisible();
        }

        public CorrespondenceSearchOutcome Search(CorrespondenceScenario s)
        {
            var page = Page;
            page.SetCorrespondenceType(s.CorrespondenceType);
            page.ClickSearch();

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                if (page.HasSubjectLink(s.ExpectedSubject))
                    return CorrespondenceSearchOutcome.Found;
                if (page.HasNoResults())
                    return CorrespondenceSearchOutcome.NoResults;
                Thread.Sleep(500);
            }
            return CorrespondenceSearchOutcome.Timeout;
        }
    }
}

using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using TestDataModels;

namespace TC.ProviderSpecialtySearch.Pages
{
    public enum SpecialtySearchOutcome { Found, NoResults, Timeout }

    public class SpecialtySearchResult
    {
        public SpecialtySearchOutcome Outcome { get; init; }
        public IReadOnlyList<Dictionary<string, string>> Rows { get; init; } = new List<Dictionary<string, string>>();
    }

    public class ProviderSpecialtySearchSteps
    {
        private const string P = ProviderSpecialtySearchPage.IdPrefix;
        private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public ProviderSpecialtySearchSteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public ProviderSpecialtySearchPage Page => new(_driver);

        // Provider Specialty Search is reached directly from the hamburger menu - unlike
        // Search PA/Remittance Advice/ORP, it does NOT go through Self Service or
        // FinancialProviderInformationPage at all (confirmed from a recorded session,
        // ohpnm-e2e_omes_maximus_Provider_Specialty_Search.spec.js: Menu -> "Provider
        // Specialty Search" link directly).
        public void OpenProviderSpecialtySearch()
        {
            _driver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
            _driver.CreateSmartElement(By.XPath("//a[normalize-space()='Provider Specialty Search']")).Element.Click();

            new WebDriverWait(_driver, SearchTimeout).Until(d => d.FindElements(By.Id(P + "txtMedicaidID")).Any(e => e.Displayed));
        }

        public SpecialtySearchResult Search(ProviderSpecialtyScenario s)
        {
            var field = _driver.FindElement(By.Id(P + "txtMedicaidID"));
            field.Clear();
            field.SendKeys(s.MedicaidId);

            var page = Page;
            ((IJavaScriptExecutor)_driver).ExecuteScript($"document.getElementById('{P}btnSearch').click();");

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                var rows = page.ResultRows();
                if (rows.Count > 0)
                    return new SpecialtySearchResult { Outcome = SpecialtySearchOutcome.Found, Rows = rows };
                if (page.HasNoResults())
                    return new SpecialtySearchResult { Outcome = SpecialtySearchOutcome.NoResults };
                Thread.Sleep(500);
            }
            return new SpecialtySearchResult { Outcome = SpecialtySearchOutcome.Timeout };
        }
    }
}

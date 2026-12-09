using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using TestDataModels;

namespace TC.OrpSearch.Pages
{
    public enum OrpSearchOutcome { Found, NoResults, Timeout }

    public class OrpSearchResult
    {
        public OrpSearchOutcome Outcome { get; init; }
        public IReadOnlyList<Dictionary<string, string>> Rows { get; init; } = new List<Dictionary<string, string>>();
    }

    public class OrpSearchSteps
    {
        private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public OrpSearchSteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public OrpSearchPage Page => new(_driver);

        public void OpenOrpSearch(string providerMedicaidId)
        {
            _driver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
            _driver.CreateSmartElement(By.XPath("//a[normalize-space()='Self Service']")).Element.Click();

            var providerPage = new FinancialProviderInformationPage(_driver);
            providerPage.WaitUntilElementIsVisible();
            providerPage.TxtMedicaid.Set(providerMedicaidId);
            providerPage.LnlBtnORPProviderSearch.Click();

            new WebDriverWait(_driver, SearchTimeout).Until(d => d.FindElements(By.Id("txtNPI")).Any(e => e.Displayed));
        }

        public OrpSearchResult Search(OrpScenario s)
        {
            var page = Page;

            var npi = _driver.FindElement(By.Id("txtNPI"));
            npi.Clear();
            npi.SendKeys(s.Npi);

            if (s.DateOfService != null)
            {
                var dos = _driver.FindElement(By.Id("txtDOS"));
                dos.Click();
                dos.SendKeys(Keys.Control + "a");
                dos.SendKeys(s.DateOfService.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture));
                dos.SendKeys(Keys.Tab);
                ((IJavaScriptExecutor)_driver).ExecuteScript("document.body.click();");
            }

            ((IJavaScriptExecutor)_driver).ExecuteScript("document.getElementById('btnSearch').click();");

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                var rows = page.ResultRows();
                if (rows.Count > 0)
                    return new OrpSearchResult { Outcome = OrpSearchOutcome.Found, Rows = rows };
                if (page.HasNoResults())
                    return new OrpSearchResult { Outcome = OrpSearchOutcome.NoResults };
                Thread.Sleep(500);
            }
            return new OrpSearchResult { Outcome = OrpSearchOutcome.Timeout };
        }
    }
}

using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using TestDataModels;

namespace TC.ClaimsSearch.Pages
{
    public enum ClaimsSearchOutcome { Found, NoResults, Timeout }

    public class ClaimsSearchResult
    {
        public ClaimsSearchOutcome Outcome { get; init; }
        public IReadOnlyList<Dictionary<string, string>> Rows { get; init; } = new List<Dictionary<string, string>>();
    }

    public class ClaimsSearchSteps
    {
        private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public ClaimsSearchSteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public ClaimsSearchPage Page => new(_driver);

        public void OpenClaimsSearch(string providerMedicaidId)
        {
            _driver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
            _driver.CreateSmartElement(By.XPath("//a[normalize-space()='Self Service']")).Element.Click();

            var providerPage = new FinancialProviderInformationPage(_driver);
            providerPage.WaitUntilElementIsVisible();
            providerPage.TxtMedicaid.Set(providerMedicaidId);
            providerPage.LnkBtnClaims.Click();

            Page.WaitUntilElementIsVisible();
        }

        public ClaimsSearchResult Search(ClaimsScenario s)
        {
            var page = Page;
            page.SetPayerName(s.PayerName);

            if (!string.IsNullOrEmpty(s.RaDate))
            {
                var raDate = page.txtRaDate;
                raDate.Click();
                raDate.SendKeys(Keys.Control + "a");
                raDate.SendKeys(s.RaDate);
                raDate.SendKeys(Keys.Tab);
                ((IJavaScriptExecutor)_driver).ExecuteScript("document.body.click();");
            }

            ((IJavaScriptExecutor)_driver).ExecuteScript("document.getElementById('btnSearch').click();");

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                if (page.HasClaimNumberButton(s.ExpectedClaimNumber))
                    return new ClaimsSearchResult { Outcome = ClaimsSearchOutcome.Found, Rows = page.ResultRows() };
                var rows = page.ResultRows();
                if (rows.Count > 0)
                    return new ClaimsSearchResult { Outcome = ClaimsSearchOutcome.Found, Rows = rows };
                if (page.HasNoResults())
                    return new ClaimsSearchResult { Outcome = ClaimsSearchOutcome.NoResults };
                Thread.Sleep(500);
            }
            return new ClaimsSearchResult { Outcome = ClaimsSearchOutcome.Timeout };
        }
    }
}

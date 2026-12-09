using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using TestDataModels;

namespace TC.RemittanceAdviceSearch.Pages
{
    public enum RASearchOutcome { Found, NoResults, Validation, Timeout }

    public class RASearchResult
    {
        public RASearchOutcome Outcome { get; init; }
        public IReadOnlyList<Dictionary<string, string>> Rows { get; init; } = new List<Dictionary<string, string>>();
        public string Message { get; init; } = "";
    }

    public class SearchRASteps
    {
        private const string P = SearchRAPage.IdPrefix;
        private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public SearchRASteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public SearchRAPage Page => new(_driver);

        public void OpenSearchRA(string providerMedicaidId)
        {
            _driver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
            _driver.CreateSmartElement(By.XPath("//a[normalize-space()='Self Service']")).Element.Click();

            var providerPage = new FinancialProviderInformationPage(_driver);
            providerPage.WaitUntilElementIsVisible();
            providerPage.TxtMedicaid.Set(providerMedicaidId);
            providerPage.LnkBtnRemittance.Click();

            new WebDriverWait(_driver, SearchTimeout).Until(d => d.FindElements(By.Id(P + "btnSearch")).Any(e => e.Displayed));
        }

        public RASearchResult Search(RemittanceAdviceScenario s)
        {
            Select("ddlPrimaryDestinationPayer", s.DestinationPayerName);
            Type("txtRANumber", s.RANumber);
            Type("txtICN", s.ICN);
            TypeDate("txtDateAvailableFrom", s.DateAvailableFrom);
            TypeDate("txtDateAvailableTo", s.DateAvailableTo);

            var alert = ClickAndWait("btnSearch");
            var page = Page;
            if (alert != null)
                return new RASearchResult { Outcome = RASearchOutcome.Validation, Message = alert };

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                var rows = page.ResultRows();
                if (rows.Count > 0)
                    return new RASearchResult { Outcome = RASearchOutcome.Found, Rows = rows, Message = page.Messages() };
                if (page.HasNoResults())
                    return new RASearchResult { Outcome = RASearchOutcome.NoResults, Message = page.Messages() };
                var messages = page.Messages();
                if (messages.Length > 0)
                    return new RASearchResult { Outcome = RASearchOutcome.Validation, Message = messages };
                Thread.Sleep(500);
            }
            return new RASearchResult { Outcome = RASearchOutcome.Timeout, Message = $"No results or message shown within {SearchTimeout.TotalSeconds:0} seconds." };
        }

        public static string Format(DateTime? value) => value?.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture) ?? "";

        private void Type(string id, string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            var element = _driver.FindElement(By.Id(P + id));
            element.Clear();
            element.SendKeys(value);
        }

        private void TypeDate(string id, DateTime? value)
        {
            if (value == null) return;
            var element = _driver.FindElement(By.Id(P + id));
            element.Click();
            element.SendKeys(Keys.Control + "a");
            element.SendKeys(value.Value.ToString("MMddyyyy", CultureInfo.InvariantCulture));
            element.SendKeys(Keys.Tab);
            ((IJavaScriptExecutor)_driver).ExecuteScript("document.body.click();");
        }

        private void Select(string id, string? text)
        {
            if (string.IsNullOrEmpty(text)) return;
            new SelectElement(_driver.FindElement(By.Id(P + id))).SelectByText(text);
        }

        private string? ClickAndWait(string buttonId)
        {
            var js = (IJavaScriptExecutor)_driver;
            js.ExecuteScript("document.body.setAttribute('data-ra-wait','1');");
            try
            {
                js.ExecuteScript($"document.getElementById('{P}{buttonId}').click();");
            }
            catch (UnhandledAlertException)
            {
            }

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                try
                {
                    var alert = _driver.SwitchTo().Alert();
                    var text = alert.Text;
                    alert.Accept();
                    return string.IsNullOrWhiteSpace(text) ? "(browser alert)" : text.Trim();
                }
                catch (NoAlertPresentException)
                {
                }

                try
                {
                    var reloaded = js.ExecuteScript("return document.body.getAttribute('data-ra-wait') == null && document.readyState == 'complete';") as bool? ?? false;
                    if (reloaded) break;
                    if (Page.Messages().Contains("required", StringComparison.OrdinalIgnoreCase)) break;
                }
                catch (WebDriverException)
                {
                }
                Thread.Sleep(500);
            }
            Thread.Sleep(1000);
            return null;
        }
    }
}

using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using TestDataModels;

namespace TC.PriorAuthSearch.Pages
{
    public enum PASearchOutcome { Found, NoResults, Validation, Timeout }

    public class PASearchResult
    {
        public PASearchOutcome Outcome { get; init; }
        public IReadOnlyList<Dictionary<string, string>> Rows { get; init; } = new List<Dictionary<string, string>>();
        public string Message { get; init; } = "";
    }

    public class SearchPASteps
    {
        private const string P = SearchPAPage.IdPrefix;
        private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public SearchPASteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public SearchPAPage Page => new(_driver);

        public void OpenSearchPA(string providerMedicaidId)
        {
            _driver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
            _driver.CreateSmartElement(By.XPath("//a[normalize-space()='Self Service']")).Element.Click();

            var providerPage = new FinancialProviderInformationPage(_driver);
            providerPage.WaitUntilElementIsVisible();
            providerPage.TxtMedicaid.Set(providerMedicaidId);
            providerPage.lnkBtnPriorAuth.Click();

            new WebDriverWait(_driver, SearchTimeout).Until(d => d.FindElements(By.Id(P + "btnSearch")).Any(e => e.Displayed));
        }

        public PASearchResult Search(SearchPAScenario s)
        {
            Type("txtPriorAuthNumber", s.PriorAuthorizationNumber);
            Type("txtPatientTrackingNumber", s.PatientTrackingNumber);
            Type("txtMedicaidBillingNumber", s.MedicaidBillingNumber);
            Type("txtICDCode", s.IcdProcedureCode);
            TypeDate("txtBirthDate", s.DateOfBirth);
            Type("txtProcedureCode", s.ProcedureCode);
            TypeDate("txtSubmissiondate", s.PASubmissionDate);
            Type("txtRevenuecode", s.RevenueCode);
            Select("ddlStatus", s.Status);
            Type("txtDiagnoisCode", s.DiagnosisCode);
            Type("txtorderProvnpi", s.OrderingProviderNpi);
            TypeDate("txtPAEffDate", s.PAEffectiveDate);
            Select("ddlPayerName", s.PayerName);
            TypeDate("txtPAExpDate", s.PAExpirationDate);
            Select("ddlAssignment", s.AssignmentType);
            Select("ddlPageSize", s.MaxRecords);

            var alert = ClickAndWait("btnSearch");
            var page = Page;
            if (alert != null)
                return new PASearchResult { Outcome = PASearchOutcome.Validation, Message = alert };

            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                var rows = page.ResultRows();
                if (rows.Count > 0)
                    return new PASearchResult { Outcome = PASearchOutcome.Found, Rows = rows, Message = page.Messages() };
                if (page.HasNoResults())
                    return new PASearchResult { Outcome = PASearchOutcome.NoResults, Message = page.Messages() };
                var messages = page.Messages();
                if (messages.Length > 0)
                    return new PASearchResult { Outcome = PASearchOutcome.Validation, Message = messages };
                Thread.Sleep(500);
            }
            return new PASearchResult { Outcome = PASearchOutcome.Timeout, Message = $"No results, 'No search results found' or message within {SearchTimeout.TotalSeconds:0} seconds." };
        }

        public void Clear() => ClickAndWait("btnClear");

        public bool OpenPa(string paNumber)
        {
            var link = _driver.FindElements(By.XPath($"//table[contains(@id,'gvPasearch')]//a[normalize-space()='{paNumber}']")).FirstOrDefault();
            if (link == null) return false;

            var handles = _driver.WindowHandles.Count;
            ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", link);
            var end = DateTime.Now + SearchTimeout;
            while (DateTime.Now < end)
            {
                if (_driver.WindowHandles.Count > handles)
                    _driver.SwitchTo().Window(_driver.WindowHandles.Last());
                try
                {
                    var onDetail = !_driver.Url.Contains("SearchPriorAuthorization", StringComparison.OrdinalIgnoreCase)
                                   || _driver.FindElements(By.Id(P + "btnSearch")).Count == 0;
                    var containsPa = ((IJavaScriptExecutor)_driver).ExecuteScript(
                        "var v = Array.from(document.querySelectorAll('input,textarea,select,option')).map(e => e.value || e.textContent).join(' ');" +
                        "return ((document.body ? document.body.innerText : '') + ' ' + v).indexOf(arguments[0]) >= 0;", paNumber) as bool? ?? false;
                    if (onDetail && ((IJavaScriptExecutor)_driver).ExecuteScript("return document.readyState") as string == "complete"
                        && containsPa)
                        return true;
                }
                catch (WebDriverException)
                {
                }
                Thread.Sleep(500);
            }
            return false;
        }

        // Like OpenPa, but only requires the PA detail page itself to have loaded - the
        // detail form doesn't necessarily render the PA number as readable text/value,
        // so readiness is judged by the page (left the search URL, document complete,
        // and - once present - the "PA Status:" field).
        public bool OpenPaDetail(string paNumber)
        {
            var link = _driver.FindElements(By.XPath($"//table[contains(@id,'gvPasearch')]//a[normalize-space()='{paNumber}']")).FirstOrDefault();
            if (link == null) return false;

            var handles = _driver.WindowHandles.Count;
            ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", link);
            var end = DateTime.Now + SearchTimeout;
            DateTime? loadedSince = null;
            while (DateTime.Now < end)
            {
                if (_driver.WindowHandles.Count > handles)
                    _driver.SwitchTo().Window(_driver.WindowHandles.Last());
                try
                {
                    var onDetail = !_driver.Url.Contains("SearchPriorAuthorization", StringComparison.OrdinalIgnoreCase)
                                   || _driver.FindElements(By.Id(P + "btnSearch")).Count == 0;
                    if (onDetail && ((IJavaScriptExecutor)_driver).ExecuteScript("return document.readyState") as string == "complete")
                    {
                        if (_driver.FindElements(By.XPath("//*[normalize-space(text())='PA Status:']")).Any())
                            return true;
                        loadedSince ??= DateTime.Now;
                        if (DateTime.Now - loadedSince > TimeSpan.FromSeconds(10))
                            return true;
                    }
                }
                catch (WebDriverException)
                {
                }
                Thread.Sleep(500);
            }
            return false;
        }

        public string PaStatus()
        {
            var label = _driver.FindElements(By.XPath("//*[normalize-space(text())='PA Status:']")).FirstOrDefault();
            if (label == null) return "";

            var sibling = label.FindElements(By.XPath("./following-sibling::*[normalize-space()][1]")).FirstOrDefault();
            var siblingValue = sibling == null
                ? ""
                : sibling.TagName.Equals("input", StringComparison.OrdinalIgnoreCase)
                    ? sibling.GetAttribute("value")
                    : sibling.Text;
            if (!string.IsNullOrWhiteSpace(siblingValue)) return siblingValue.Trim();

            var input = _driver.FindElements(By.XPath("//*[normalize-space(text())='PA Status:']/following::input[1]")).FirstOrDefault();
            return (input?.GetAttribute("value") ?? "").Trim();
        }

        public void CloseExtraWindows()
        {
            while (_driver.WindowHandles.Count > 1)
            {
                _driver.SwitchTo().Window(_driver.WindowHandles.Last());
                _driver.Close();
            }
            _driver.SwitchTo().Window(_driver.WindowHandles.First());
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
            js.ExecuteScript("document.body.setAttribute('data-spa-wait','1');");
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
                    var reloaded = js.ExecuteScript("return document.body.getAttribute('data-spa-wait') == null && document.readyState == 'complete';") as bool? ?? false;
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


using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SdetToolbox.Pages;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BasePageHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.RemittanceAdviceSearch.Pages
{
    public class SearchRAPage : BasePage
    {
        IWebDriver webDriver;
        public SearchRAPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
            string url = this.webDriver.Url;
        }

        public const string IdPrefix = "ctl00_MainContent_ERemittanceAdvice_";

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.XPath($"//*[@id='{IdPrefix}sepInstructions']"), TimeoutConfiguration.Element);
        }

        public IWebElement ddlPrimaryDestinationPayer
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "ddlPrimaryDestinationPayer")).Element;
            }
        }

        public IWebElement txtRANumber
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "txtRANumber")).Element;
            }
        }

        public IWebElement txtICN
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "txtICN")).Element;
            }
        }

        public IWebElement txtDateAvailableFrom
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "txtDateAvailableFrom")).Element;
            }
        }

        public IWebElement txtDateAvailableTo
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "txtDateAvailableTo")).Element;
            }
        }

        public IWebElement btnSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "btnSearch")).Element;
            }
        }

        public IWebElement btnClear
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "btnClear")).Element;
            }
        }

        public void SetPrimaryDestinationPayer(string payerType)
        {
            if (!string.IsNullOrEmpty(payerType))
            {
                SelectElement assignedType = new SelectElement(ddlPrimaryDestinationPayer);
                assignedType.SelectByText(payerType);
            }
        }

        private const string ReadRowsScript = @"
var clean = t => (t || '').replace(/\s+/g, ' ').trim();
var table = document.getElementById('" + IdPrefix + @"gvRemittanceAdvicesearch')
  || Array.from(document.querySelectorAll('table')).find(t => Array.from(t.querySelectorAll('th')).some(h => clean(h.textContent) === 'RA Number'));
if (!table) return '[]';
var heads = Array.from(table.querySelectorAll('th')).map(h => clean(h.textContent));
return JSON.stringify(Array.from(table.querySelectorAll('tr'))
  .filter(r => r.querySelectorAll('td').length === heads.length)
  .map(r => { var o = {}; Array.from(r.querySelectorAll('td')).forEach((c, i) => o[heads[i]] = clean(c.textContent)); return o; }));";

        private const string ReadMessagesScript = @"
return Array.from(document.querySelectorAll('span,div,label,td,li,font,p'))
  .filter(e => e.children.length === 0 && e.offsetParent !== null)
  .map(e => e.textContent.replace(/\s+/g, ' ').trim())
  .filter(t => t.length > 1 && t.length < 200 && !/asterisk/i.test(t) && !/may take up to/i.test(t)
    && /required|invalid|valid|please|must|cannot|no search results|no record|no data|error|greater|before|after|digit|format/i.test(t))
  .filter((t, i, all) => all.indexOf(t) === i)
  .join(' || ');";

        public IReadOnlyList<Dictionary<string, string>> ResultRows()
        {
            var json = ((IJavaScriptExecutor)webDriver).ExecuteScript(ReadRowsScript) as string;
            return string.IsNullOrEmpty(json)
                ? new List<Dictionary<string, string>>()
                : System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json) ?? new List<Dictionary<string, string>>();
        }

        public string Messages() => ((IJavaScriptExecutor)webDriver).ExecuteScript(ReadMessagesScript) as string ?? "";

        // The empty-row class used by this grid hasn't been confirmed against a real "no
        // results" run yet (the older TC.SearchRA test only printed whatever text it found,
        // never asserted on it) - falls back to "zero rows returned" via ResultRows().
        public bool HasNoResults() =>
            webDriver.FindElements(By.ClassName("gridViewEmptyRow")).Any(e => e.Displayed)
            || webDriver.FindElements(By.XPath("//td[contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no record') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no search result') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no data')]")).Any(e => e.Displayed);
    }
}

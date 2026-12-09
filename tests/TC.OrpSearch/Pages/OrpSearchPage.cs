using OpenQA.Selenium;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using System;
using System.Collections.Generic;
using System.Linq;
using BasePageHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.OrpSearch.Pages
{
    // Unlike the other Self-Service feature pages (Search PA, Remittance Advice), the ORP
    // Search page's own controls use plain ids with no "ctl00_MainContent_..." prefix -
    // confirmed from the recorded session (#txtNPI, #txtDOS, #btnSearch), not a different
    // page/iframe (the recording has no frame-switching).
    public class OrpSearchPage : BasePage
    {
        IWebDriver webDriver;
        public OrpSearchPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
        }

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.Id("txtNPI"), TimeoutConfiguration.Element);
        }

        public IWebElement txtNPI
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("txtNPI")).Element;
            }
        }

        public IWebElement txtDOS
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("txtDOS")).Element;
            }
        }

        public IWebElement btnSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("btnSearch")).Element;
            }
        }

        private const string ReadRowsScript = @"
var clean = t => (t || '').replace(/[\u2190-\u21FF]/g,'').replace(/\s+/g, ' ').trim();
var table = Array.from(document.querySelectorAll('table')).find(t => Array.from(t.querySelectorAll('th')).some(h => clean(h.textContent) === 'NPI'));
if (!table) return '[]';
var heads = Array.from(table.querySelectorAll('th')).map(h => clean(h.textContent));
return JSON.stringify(Array.from(table.querySelectorAll('tr'))
  .filter(r => r.querySelectorAll('td').length === heads.length)
  .map(r => { var o = {}; Array.from(r.querySelectorAll('td')).forEach((c, i) => o[heads[i]] = clean(c.textContent)); return o; }));";

        public IReadOnlyList<Dictionary<string, string>> ResultRows()
        {
            var json = ((IJavaScriptExecutor)webDriver).ExecuteScript(ReadRowsScript) as string;
            return string.IsNullOrEmpty(json)
                ? new List<Dictionary<string, string>>()
                : System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json) ?? new List<Dictionary<string, string>>();
        }

        public bool HasNoResults() =>
            webDriver.FindElements(By.XPath("//*[contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no record') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no search result') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no provider')]")).Any(e => e.Displayed);
    }
}

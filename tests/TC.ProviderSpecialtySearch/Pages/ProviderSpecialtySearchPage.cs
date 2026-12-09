using OpenQA.Selenium;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using System;
using System.Collections.Generic;
using System.Linq;
using BasePageHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.ProviderSpecialtySearch.Pages
{
    public class ProviderSpecialtySearchPage : BasePage
    {
        IWebDriver webDriver;
        public ProviderSpecialtySearchPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
        }

        public const string IdPrefix = "ctl00_MainContent_ucProvSpecialtySearch_";

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.Id(IdPrefix + "txtMedicaidID"), TimeoutConfiguration.Element);
        }

        public IWebElement txtMedicaidID
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "txtMedicaidID")).Element;
            }
        }

        public IWebElement btnSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "btnSearch")).Element;
            }
        }

        private const string ReadRowsScript = @"
var clean = t => (t || '').replace(/[\u2190-\u21FF]/g,'').replace(/\s+/g, ' ').trim();
var table = document.getElementById('" + IdPrefix + @"grdSpecSearchResults')
  || Array.from(document.querySelectorAll('table')).find(t => Array.from(t.querySelectorAll('th')).some(h => clean(h.textContent) === 'Medicaid ID'));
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
            webDriver.FindElements(By.XPath("//*[contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no record') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no search result') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no data')]")).Any(e => e.Displayed);
    }
}

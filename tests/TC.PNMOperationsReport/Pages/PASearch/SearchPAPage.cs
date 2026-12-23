 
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

namespace TC.PriorAuthSearch.Pages
{
    public class SearchPAPage : BasePage
    {
        IWebDriver webDriver;
        public SearchPAPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
            string url = this.webDriver.Url;
        }

        public IWebElement lnkBtnSearchPA
        {
            get
            {
                return webDriver.CreateSmartElement(By.XPath($"//span[text()='Search PA']")).Element;
            }
        }
        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.XPath("//*[@id='priorauthSearch']"), TimeoutConfiguration.Element);
        }
        public IWebElement ddlStatus
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_ddlStatus")).Element;
            }
        }
        public IWebElement ddlPayerName
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_ddlPayerName")).Element;
            }
        }
        public IWebElement ddlAssignment
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_ddlAssignment")).Element;
            }
        }
        public IWebElement txtPriorAuthNumber
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtPriorAuthNumber")).Element;
            }
        }

        public IWebElement txtSubmissiondate
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtSubmissiondate")).Element;
            }
        }

 
        public IWebElement txtPatientTrackingNumber
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtPatientTrackingNumber")).Element;
            }
        }
        public IWebElement txtMedicaidBillingNumber
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtMedicaidBillingNumber")).Element;
            }
        }
        public IWebElement txtICDCode
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtICDCode")).Element;
            }
        }

        public IWebElement txtProcedureCode
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtProcedureCode")).Element;
            }
        }
        public IWebElement txtRevenuecode
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtRevenuecode")).Element;
            }
        }
        public IWebElement txtBirthDate
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtBirthDate")).Element;
            }
        }
        public IWebElement txtDiagnoisCode
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtDiagnoisCode")).Element;
            }
        }
        public IWebElement txtorderProvnpi
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtorderProvnpi")).Element;
            }
        }
        public IWebElement txtPAEffDate
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtPAEffDate")).Element;
            }
        }
        public IWebElement txtPAExpDate
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_txtPAExpDate")).Element;
            }
        }
        public IWebElement btnSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_btnSearch")).Element;
            }
        }
        public IWebElement btnClear
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("ctl00_MainContent_SearchPriorAuthorization_btnClear")).Element;
            }
        }

        public const string IdPrefix = "ctl00_MainContent_SearchPriorAuthorization_";

        private const string ReadRowsScript = @"
var clean = t => (t || '').replace(/\s+/g, ' ').trim();
var table = document.getElementById('" + IdPrefix + @"gvPasearch')
  || Array.from(document.querySelectorAll('table')).find(t => Array.from(t.querySelectorAll('th')).some(h => clean(h.textContent) === 'PA Number'));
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
    && /required|invalid|valid|please|must|cannot|no search results|no record|error|greater|before|after|digit|format/i.test(t))
  .filter((t, i, all) => all.indexOf(t) === i)
  .join(' || ');";

        public By NoResultsCell => By.XPath("//td[normalize-space()='No search results found']");

        public IReadOnlyList<Dictionary<string, string>> ResultRows()
        {
            var json = ((IJavaScriptExecutor)webDriver).ExecuteScript(ReadRowsScript) as string;
            return string.IsNullOrEmpty(json)
                ? new List<Dictionary<string, string>>()
                : System.Text.Json.JsonSerializer.Deserialize<List<Dictionary<string, string>>>(json) ?? new List<Dictionary<string, string>>();
        }

        public string Messages() => ((IJavaScriptExecutor)webDriver).ExecuteScript(ReadMessagesScript) as string ?? "";

        public bool HasNoResults() => webDriver.FindElements(NoResultsCell).Any(e => e.Displayed);

        public string PageNotice() =>
            webDriver.FindElements(By.XPath("//*[normalize-space()='No Data Found']")).Any(e => e.Displayed) ? "page shows 'No Data Found'" : $"page {webDriver.Url}";

        public string FieldValue(string id)
        {
            var element = webDriver.FindElements(By.Id(IdPrefix + id)).FirstOrDefault();
            if (element == null) return "";
            return element.TagName.Equals("select", StringComparison.OrdinalIgnoreCase)
                ? new SelectElement(element).SelectedOption.Text.Trim()
                : (element.GetAttribute("value") ?? "").Trim();
        }

        public void SetPayerName(string payerType)
        {
            if (!string.IsNullOrEmpty(payerType))
            {
                SelectElement assignedType = new SelectElement(ddlPayerName);
                assignedType.SelectByText(payerType);
            }
        }
        public void SetSearchPAStatus(string status)
        {
            if (!string.IsNullOrEmpty(status))
            {
                SelectElement assignedType = new SelectElement(ddlStatus);
                assignedType.SelectByText(status);
            }
        }
        public void SetAssignment(string assignmentType)
        {
            if (!string.IsNullOrEmpty(assignmentType))
            {
                SelectElement assignedType = new SelectElement(ddlAssignment);
                assignedType.SelectByText(assignmentType);
            }
        }
    }

}

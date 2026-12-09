using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using System;
using System.Collections.Generic;
using System.Linq;
using BasePageHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.CorrespondenceSearch.Pages
{
    public class CorrespondenceSearchPage : BasePage
    {
        IWebDriver webDriver;
        public CorrespondenceSearchPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
        }

        public const string IdPrefix = "ctl00_MainContent_uc9Correspondence_";

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.Id(IdPrefix + "ddlCorrespondenceType"), TimeoutConfiguration.Element);
        }

        public IWebElement ddlCorrespondenceType
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "ddlCorrespondenceType")).Element;
            }
        }

        public void SetCorrespondenceType(string correspondenceType)
        {
            new SelectElement(ddlCorrespondenceType).SelectByText(correspondenceType);
        }

        public IWebElement btnSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id(IdPrefix + "btnSearch")).Element;
            }
        }

        public void ClickSearch()
        {
            ((IJavaScriptExecutor)webDriver).ExecuteScript($"document.getElementById('{IdPrefix}btnSearch').click();");
        }

        public By SubjectLink(string subject) =>
            By.XPath($"//table[contains(@id,'{IdPrefix}gvCorrespondencesearch')]//a[normalize-space()={XPathLiteral(subject)}]");

        public bool HasSubjectLink(string subject) =>
            webDriver.FindElements(SubjectLink(subject)).Any(e => e.Displayed);

        public bool HasNoResults() =>
            webDriver.FindElements(By.XPath("//*[contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no record') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no correspondence') or contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'no data')]")).Any(e => e.Displayed);

        private static string XPathLiteral(string value) =>
            !value.Contains('\'') ? $"'{value}'" : "concat('" + value.Replace("'", "', \"'\", '") + "')";
    }
}

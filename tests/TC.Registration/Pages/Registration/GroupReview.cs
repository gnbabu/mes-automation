using System;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Pages;
using SeleniumExtensions.Extensions;
using Selenium.BaseComponents.Utilities;
using OpenQA.Selenium;
using TestDataModels;
using SeleniumExtensions.Configurations;
using Selenium.BaseComponents.Data;

namespace TC.ProviderDataEntry.Pages.Registration
{
    public class GroupReview : BasePage
    {
        IWebDriver webDriver;
        string RegID;

        public GroupReview(IWebDriver webDriver, string RegID) : base(webDriver)
        {

            this.webDriver = webDriver;

            string url = this.webDriver.Url;

            if (!string.IsNullOrEmpty(RegID))
            {
                this.RegID = RegID;
            }
            else
            {
                var regIDTag = url.Split('?').Last();
                var regID = regIDTag.Split('=').Last();
                this.RegID = regID;
            }
        }

        public IWebElement txtRegID
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id("txtRegID")).Element;
            }
        }

        public IWebElement Search
        {
            get
            {
                return webDriver.CreateSmartElement(By.XPath($"//*[@id=\"btnSearch\"]")).Element;
            }
        }

        public IWebElement ProviderSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.XPath("//nav[@aria-label='Left Sidebar Menu']//a[normalize-space()='Provider Search']")).Element;
            }
        }
       
        public void WaitUntilRowCountIsVisible()
        {
            PageHelper.WaitUntilElementIsVisible(webDriver, By.XPath("//*[@id=\"lblRowCount\"]"), TimeoutConfiguration.Element);
        }

        public IWebElement Review
        {
            get
            {
                return webDriver.CreateSmartElement(By.XPath($"//table[@id='tblProviders']//a[normalize-space()='Review']")).Element;
            }
        }
        public IWebElement SidebarMenu
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"menu")).Element;
            }
        }

    }
}

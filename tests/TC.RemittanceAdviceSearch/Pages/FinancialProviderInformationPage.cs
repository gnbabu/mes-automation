using OpenQA.Selenium;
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
    public class FinancialProviderInformationPage : BasePage
    {
        IWebDriver webDriver;

        public FinancialProviderInformationPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
            string url = this.webDriver.Url;
        }

        public IWebElement lblTitle
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"lblTitle")).Element;
            }
        }

        public IWebElement TxtMedicaid
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"ctl00_MainContent_txtMedicaidNumber")).Element;
            }
        }

        public IWebElement lnkBtnPriorAuth
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"ctl00_MainContent_lnkBtnPriorAuth")).Element;
            }
        }

        // The Remittance Advice feature link - distinct from lnkBtnPriorAuth, confirmed
        // against the real page via a recorded session (ohpnm-e2e_omes_maximus_Remittance_
        // Advice_Search.spec.js, "View Remittance Advice" -> #ctl00_MainContent_lnkBtnRemittance).
        public IWebElement LnkBtnRemittance
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"ctl00_MainContent_lnkBtnRemittance")).Element;
            }
        }

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.XPath("//*[@id='lblTitle']"), TimeoutConfiguration.Element);
        }
    }
}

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

namespace TC.CorrespondenceSearch.Pages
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

        // There's no recorded evidence of a dedicated "Correspondence" entry link directly
        // on this page (the recorded session, ohpnm-e2e_omes_maximus_Correspondence_Search.
        // spec.js, reaches Correspondence by first opening Remittance Advice - a known-real
        // link, already used by TC.RemittanceAdviceSearch - then clicking "Correspondence"
        // in that page's own feature icon bar). Reusing the same proven entry point here
        // rather than guessing an unconfirmed id.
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

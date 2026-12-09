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

namespace TC.OrpSearch.Pages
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

        // The Ordering, Referring, & Prescribing Search feature link - confirmed against the
        // real page via a recorded session (ohpnm-e2e_omes_maximus_ORP_Search.spec.js,
        // "Ordering, Referring, & Prescribing Search" -> #ctl00_MainContent_lnlBtnORPProviderSearch).
        // Note the real id's typo - "lnl" not "lnk" - confirmed from the recording, not a
        // transcription mistake here.
        public IWebElement LnlBtnORPProviderSearch
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"ctl00_MainContent_lnlBtnORPProviderSearch")).Element;
            }
        }

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.XPath("//*[@id='lblTitle']"), TimeoutConfiguration.Element);
        }
    }
}

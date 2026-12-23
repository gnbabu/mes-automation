using OpenQA.Selenium;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using BasePageHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.HospiceEnrollment.Pages
{
    public class FinancialProviderInformationPage : BasePage
    {
        IWebDriver webDriver;

        public FinancialProviderInformationPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
        }

        public IWebElement TxtMedicaid
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"ctl00_MainContent_txtMedicaidNumber")).Element;
            }
        }

        // The View Hospice feature link - confirmed against the real page via a recorded
        // session (ohpnm-e2e_omes_maximus_2026-12-23_21-45-55.spec.js, "View Hospice" ->
        // #ctl00_MainContent_lnkBtnHospice).
        public IWebElement LnkBtnHospice
        {
            get
            {
                return webDriver.CreateSmartElement(By.Id($"ctl00_MainContent_lnkBtnHospice")).Element;
            }
        }

        public void WaitUntilElementIsVisible()
        {
            BasePageHelper.WaitUntilElementIsVisible(webDriver, By.XPath("//*[@id='lblTitle']"), TimeoutConfiguration.Element);
        }
    }
}

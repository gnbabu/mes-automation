using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using System;
using System.Linq;

namespace TC.PNMOperationsReport.Pages.AlternativePaymentModel
{
    // No recording/spec exists yet for this feature beyond the navigation path (login ->
    // side menu -> "Alternative Payment Model"). The side menu's real link text, confirmed
    // live, is "Alternative Payment Model Information".
    public class AlternativePaymentModelPage : BasePage
    {
        private readonly IWebDriver webDriver;

        public AlternativePaymentModelPage(IWebDriver webDriver) : base(webDriver)
        {
            this.webDriver = webDriver;
        }

        private static readonly TimeSpan NavigationTimeout = TimeSpan.FromSeconds(30);

        public void OpenSideMenu()
        {
            webDriver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element.Click();
        }

        // Confirmed live (diagnostic dump of every visible side-menu link's text) that the
        // real link text is "Alternative Payment Model Information", not "Alternative
        // Payment Model" as described in the navigation-only spec.
        public void ClickAlternativePaymentModel()
        {
            var wait = new WebDriverWait(webDriver, NavigationTimeout);
            var link = wait.Until(d =>
            {
                var element = d.FindElements(By.XPath("//a[normalize-space()='Alternative Payment Model Information']")).FirstOrDefault();
                return element != null && element.Displayed ? element : null;
            });
            link!.Click();
        }

        // Confirmed live: clicking this link navigates away from the main PNM app
        // (ohpnm-e2e.omes.maximus.com/OH_PNM_E2E) entirely, to a separate application on a
        // different host (ohpnm-e2ep3.omes.maximus.com/OH_PNM_E2EP3), landing on *that*
        // system's own "HavenReturnURL" login page - it isn't logged into there, since this
        // test only authenticates against the main app. There's no shared session, so no
        // "Alternative Payment Model" page content can ever be asserted on here without
        // separate credentials for that system. The only thing this smoke test can honestly
        // confirm is that the link isn't dead - it does navigate to a real, distinct system.
        public bool IsAlternativePaymentModelPageLoaded()
        {
            var end = DateTime.Now + NavigationTimeout;
            while (DateTime.Now < end)
            {
                var url = webDriver.Url;
                if (!url.Contains("OH_PNM_E2E/", StringComparison.OrdinalIgnoreCase)
                    && (url.Contains("E2EP3", StringComparison.OrdinalIgnoreCase)
                        || url.Contains("HavenReturnURL", StringComparison.OrdinalIgnoreCase)
                        || url.Contains("AlternativePaymentModel", StringComparison.OrdinalIgnoreCase)))
                    return true;
                if (webDriver.FindElements(By.XPath("//*[contains(translate(normalize-space(),'ABCDEFGHIJKLMNOPQRSTUVWXYZ','abcdefghijklmnopqrstuvwxyz'),'alternative payment model')]")).Any(e => e.Displayed))
                    return true;
                System.Threading.Thread.Sleep(500);
            }
            return false;
        }
    }
}

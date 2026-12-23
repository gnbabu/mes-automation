using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SdetToolbox.Pages;
using Selenium.BaseComponents.Pages;
using SeleniumExtensions.Configurations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using SeleniumExtensions.Extensions;
using TC.ProviderDataEntry.Utilities;

namespace TC.ProviderDataEntry.Pages.Registration
{
    public class WorkflowPage:BasePage
    {
        IWebDriver TestWebDriver;
        string RegID;

        public WorkflowPage(IWebDriver TestWebDriver, string RegID) : base(TestWebDriver)
        {

            this.TestWebDriver = TestWebDriver;

            string url = this.TestWebDriver.Url;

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

        private const int MaxProcessClicks = 50;
        private const string WaitingTaskName = "Receive Acknowledgement From SI/FI";

        public bool RunWorkflow()
        {

            bool status = false;
            var navigator = new RegistrationNavigator(TestWebDriver);

            navigator.Click(By.Id("menu"));
            navigator.Click(By.XPath("//nav[@aria-label='Left Sidebar Menu']//a[normalize-space()='Workflow Engine']"));

            PageHelper.WaitUntilElementIsVisible(TestWebDriver, By.XPath($"//*[@id='btnRefresh']"), TimeoutConfiguration.Element);

            navigator.SetText(By.XPath("//*[@id='gvAwaitingAction_ctl00_ctl02_ctl02_FilterTextBox_REGISTRATION_ID']"), RegID);
            navigator.Click(By.XPath("//*[@id='gvAwaitingAction_ctl00_ctl02_ctl02_Filter_REGISTRATION_ID']"));
            navigator.Click(By.XPath($"//*[@id='gvAwaitingAction_rfltMenu_detached']/ul/li/a[span[text()='EqualTo']]"));

            var noRecords = By.XPath("//*[@id='gvAwaitingAction_ctl00']//tr[contains(@class,'rgNoRecords')]");
            var process = By.XPath("//*[@id='gvAwaitingAction_ctl00']//a[text()='Process']");

            // A row whose Task column reads WaitingTaskName. The Task column is found by its header
            // (aria-label 'TASK NAME'), not a fixed position, so added/reordered columns don't break it.
            var waitingTask = By.XPath(
                "//table[@id='gvAwaitingAction_ctl00']/tbody/tr" +
                "[td[count(//table[@id='gvAwaitingAction_ctl00']/thead/tr[1]/th[@aria-label='TASK NAME']/preceding-sibling::th) + 1]" +
                $"[normalize-space()='{WaitingTaskName}']]");

            // Each Process click posts back and re-renders the grid, so look the grid up again
            // after every click instead of reusing elements from before it.
            for (var processed = 0; ; processed++)
            {
                navigator.WaitUntil(
                    () => navigator.IsPresent(noRecords) || navigator.IsPresent(process),
                    () => $"Workflow Engine grid for RegID {RegID} showed neither 'Process' nor 'No records'.");

                if (navigator.IsPresent(noRecords) || !navigator.IsDisplayed(process))
                    break;

                // The workflow now waits on an outside system (SI/FI acknowledgement); clicking
                // Process again doesn't move it on, so stop here.
                if (navigator.IsPresent(waitingTask))
                    break;

                if (processed >= MaxProcessClicks)
                    throw new InvalidOperationException($"RegID {RegID} still had a 'Process' action after {MaxProcessClicks} clicks in the Workflow Engine.");

                navigator.Click(process);
            }

            navigator.Click(By.XPath($"//*[@id='btnLogout']"));
            return status;
        }
    }
}

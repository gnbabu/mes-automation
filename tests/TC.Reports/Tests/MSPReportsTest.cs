using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SdetToolbox.Pages;
using Selenium.BaseComponents;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using SeleniumExtensions.Extensions;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;
using TC.MSPSupInfo.Utilities;
using static System.Net.Mime.MediaTypeNames;
using Common = Selenium.BaseComponents.Utilities.Common;
using ExecutionStatus = Selenium.BaseComponents.Utilities.ExecutionStatus;
using Screeshots = Selenium.BaseComponents.Utilities.Screeshots;
// Aliased, not a blanket `using Selenium.BaseComponents.Utilities;` - see
// TC.SearchRA/Tests/SearchRATest.cs for why (avoids a TestWebDriver.FindElement(...)
// extension-method ambiguity with SdetToolbox.Pages.PageHelper).
using TestCaseExecutionLog = Selenium.BaseComponents.Utilities.TestCaseExecutionLog;
using TestCaseLogLevel = Selenium.BaseComponents.Utilities.TestCaseLogLevel;
using TestScreenshot = Selenium.BaseComponents.Utilities.TestScreenshot;

namespace TC.Reports.Tests
{
    [TestFixture("TechAdmin")]
    public class MSPReportsTests : BaseFeatureFixture
    {
        private Screeshots? _screenshots;
        private TestCaseExecutionLog _testCaseExecutionLog;
        private readonly string _profile;

        public MSPReportsTests(string profile)
        {
            _profile = profile;
            _testCaseExecutionLog = new TestCaseExecutionLog
            {
                LogLevel = TestCaseLogLevel.Info,
                ExecutionStatus = ExecutionStatus.Running,
            };
        }

        [OneTimeSetUp]
        public async Task LoginForSuite()
        {
            await LoginByAlias(_profile);
        }

        // Shared by both [Test] methods and FillDentalPAFields - logs+screenshots one
        // step, matching the pattern already proven in TC.PriorAuthSearch/TC.SearchRA/
        // TC.SearchEligibility, but factored into one helper since this project has two
        // separate test methods (DentalPA_Submit/DentalPA_Save) plus a large shared
        // multi-section form-filling helper, all needing to log against the same
        // _testCaseExecutionLog/_screenshots instance.
        private void LogStep(string stepName, string message)
        {
            _testCaseExecutionLog.StepName = stepName;
            _testCaseExecutionLog.LogMessage = message;
            SaveLog(_testCaseExecutionLog);
            _screenshots?.screenShot.Add(Common.PrintScreenShot(TestWebDriver, stepName));
        }
        // No real test steps exist yet in this project (confirmed: DataRepository's own
        // GetAutomationData is unused/broken - checks "SearchPA", not this project's
        // flow - and this method's body was previously completely empty) - so there's
        // nothing meaningful to log step-by-step around. Wired up start/complete
        // logging + one screenshot anyway so the mechanism is proven and ready the
        // moment real test steps get added here, matching TC.PriorAuthSearch/
        // TC.SearchRA/TC.SubmitClaims.
        [Test]       
        [Category("IntegrationTests")]
        [Property("Description", "Display MSP Supplemental Information Report For All Medicaid Ids")]
        [Property("Priority", "Low")]
        [Property("TestCaseId", "TCMSPReportTest")]
        [CancelAfter(600000)]
        public void ShowAllMSPReportsTest()
        {
            _testCaseExecutionLog = new TestCaseExecutionLog
            {
                LogLevel = TestCaseLogLevel.Info,
                ExecutionStatus = ExecutionStatus.Running,
            };

            _screenshots = new Screeshots
            {
                screenShot = new List<byte[]>()
            };

            SaveLog(_testCaseExecutionLog);

            LogStep(
                "Login",
                "Successfully logged into PNM");

            OpenMSPSupplementalReport();

            //Assert.Multiple(() =>
            //{
            //    Assert.That(
            //        DisplayRefreshReportButton.Displayed,
            //        Is.True,
            //        "Display Report button was not found");

            //    Assert.That(
            //        ResultsGrid.Displayed,
            //        Is.True,
            //        "Results grid was not displayed");
            //});

            LogStep(
                "Report Page Validation",
                "MSP Supplemental Information Report loaded successfully");

            DisplayRefreshReportButton.Click();

            LogStep(
                "Display Report",
                "Clicked Display/Refresh Report button");

            new WebDriverWait(
                TestWebDriver,
                TimeSpan.FromSeconds(30))
                .Until(d =>
                    d.FindElements(
                        By.XPath("//tbody[@id='table-body']/tr"))
                    .Count > 0);

            for (int i = 0; i < 50; i++)
            {
                if (GridRows.Count > 0)
                    break;

                Thread.Sleep(1000);
            }

            Assert.That(
                GridRows.Count,
                Is.GreaterThan(0),
                "No rows were returned in the report");

            LogStep(
                "Grid Validation",
                $"Report returned {GridRows.Count} records");

            string firstRowText =
                GridRows.First().Text;

            Assert.That(
                firstRowText,
                Is.Not.Empty,
                "First row data is empty");

            LogStep(
                "Data Validation",
                $"First row loaded successfully : {firstRowText}");

            _testCaseExecutionLog.ExecutionStatus = ExecutionStatus.Passed;

            _testCaseExecutionLog.StepName =
                "Test Completed";

            _testCaseExecutionLog.LogMessage =
                "MSP Supplemental Information Report displayed successfully";

            SaveLog(_testCaseExecutionLog);

            _screenshots.screenShot.Add(
                Common.PrintScreenShot(
                    TestWebDriver,
                    "MSPReportDisplayedSuccessfully"));
        }

        private void OpenMSPSupplementalReport()
        {
            LogStep(
                "Navigation",
                "Opening sidebar menu");

            SidebarMenu.Click();

            WebDriverWait wait =
                new WebDriverWait(
                    TestWebDriver,
                    TimeSpan.FromSeconds(30));

            wait.Until(x => Reports.Displayed);

            Reports.Click();

            LogStep(
                "Navigation",
                "Opening Reports menu");

            wait.Until(x => MSPSupplReport.Displayed);

            MSPSupplReport.Click();

            LogStep(
                "Navigation",
                "Opening MSP Supplemental Information Report");

            wait.Until(x => DisplayRefreshReportButton.Displayed);
        }

        [Test]
        [TestDataFlow(typeof(TestDataModels.MspSupplementalInfoReportSearch))]
        [Category("IntegrationTests")]
        [Property("Description", "Search report by valid Medicaid Id")]
        [Property("Priority", "Low")]
        [Property("TestCaseId", "TCMSPReportValidMedIdTest")]
        [CancelAfter(600000)]
        public void SearchByValidMedicaidId()
        {
            OpenMSPSupplementalReport();
            var data = TestData.Load<TestDataModels.MspSupplementalInfoReportSearch>();
            LogStep(
                "Search By Medicaid Id",
                $"Searching using {data.MEDICAIDID}");

            MedIdTextBox.Clear();

            MedIdTextBox.SendKeys(
                data.MEDICAIDID.ToString());

            DisplayRefreshReportButton.Click();

            WaitForGridRows();

            Assert.That(
                GridRows.Count,
                Is.GreaterThan(0));

            LogStep(
                "Search Results",
                $"{GridRows.Count} records returned");
        }

        [Test]
        [Category("IntegrationTests")]
        [Property("Description", "Search report by in valid Medicaid Id")]
        [Property("Priority", "Low")]
        [Property("TestCaseId", "TCMSPReportInValidMedIdTest")]
        [CancelAfter(600000)]
        public void SearchByInvalidMedicaidId()
        {
            OpenMSPSupplementalReport();

            MedIdTextBox.Clear();

            MedIdTextBox.SendKeys("XYZ");

            DisplayRefreshReportButton.Click();

            Thread.Sleep(3000);

            string alertText = GetAlertTextIfPresent();

            if (!string.IsNullOrEmpty(alertText))
            {
                Assert.That(
                    alertText,
                    Does.Contain("No Data Returned"));
                return;
            }

            LogStep(
                "Invalid Medicaid Id",
                "No records returned");
            Assert.That(GridRows.Count, Is.EqualTo(0));
        }

        [Test]
        [TestDataFlow(typeof(TestDataModels.MspSupplementalInfoReportSearch))]
        [Category("IntegrationTests")]
        [Property("Description", "Search report by valid IRN")]
        [Property("Priority", "Low")]
        [Property("TestCaseId", "TCMSPReportValidIRNTest")]
        [CancelAfter(600000)]
        public void SearchByValidIRN()
        {
            OpenMSPSupplementalReport();

            IRNTextBox.Clear();

            var data = TestData.Load<TestDataModels.MspSupplementalInfoReportSearch>();
            IRNTextBox.SendKeys(data.IRN);

            DisplayRefreshReportButton.Click();

            WaitForGridRows();

            Assert.That(
                GridRows.Count,
                Is.GreaterThan(0));
        }
        [Test]
        [Category("IntegrationTests")]
        [Property("Description", "Search report by In valid IRN")]
        [Property("Priority", "Low")]
        [Property("TestCaseId", "TCMSPReportInValidIRNTest")]
        [CancelAfter(600000)]
        public void SearchByInvalidIRN()
        {
            OpenMSPSupplementalReport();

            IRNTextBox.Clear();

            IRNTextBox.SendKeys("XYZ");

            DisplayRefreshReportButton.Click();

            Thread.Sleep(3000);

            string alertText = GetAlertTextIfPresent();

            if (!string.IsNullOrEmpty(alertText))
            {
                Assert.That(
                    alertText,
                    Does.Contain("No Data Returned"));
                return;
            }

            Assert.That(GridRows.Count, Is.EqualTo(0));
        }

        [Test]
        [TestDataFlow(typeof(TestDataModels.MspSupplementalInfoReportSearch))]
        [Category("IntegrationTests")]
        [Property("Description", "Search report by valid IRN & MedicaId")]
        [Property("Priority", "Low")]
        [Property("TestCaseId", "TCMSPReportValidIRNMedTest")]
        [CancelAfter(600000)]
        public void SearchByValidMedicaidIdAndIRN()
        {
            OpenMSPSupplementalReport();

            var data = TestData.Load<TestDataModels.MspSupplementalInfoReportSearch>();
            MedIdTextBox.SendKeys(data.MEDICAIDID.ToString());

            IRNTextBox.SendKeys(data.IRN);

            DisplayRefreshReportButton.Click();

            WaitForGridRows();

            Assert.That(
                GridRows.Count,
                Is.GreaterThan(0));

        }

        private bool WaitForGridRows()
        {
            try
            {
                return new WebDriverWait(
                    TestWebDriver,
                    TimeSpan.FromSeconds(30))
                    .Until(driver =>
                    {
                        try
                        {
                            return driver.FindElements(
                                By.XPath("//tbody[@id='table-body']/tr"))
                                .Count > 0;
                        }
                        catch (UnhandledAlertException)
                        {
                            return true;
                        }
                    });
            }
            catch
            {
                return false;
            }
        }

        [Test]
        [Property("TestCaseId", "TCMSPReportTitle")]
        public void ValidateReportTitle()
        {
            OpenMSPSupplementalReport();

            LogStep("Report Title Validation", "Validating MSP report title");

            Assert.That(ReportTitle.Displayed, Is.True);
            Assert.That(ReportTitle.Text.Trim(), Is.EqualTo("MSP Supplemental Information"));

            LogStep("Report Title Validation", "Title validated successfully");
        }

        [Test]
        public void ValidateMedIdFieldDisplayed()
        {
            OpenMSPSupplementalReport();

            var medIdField = TestWebDriver.FindElement(
                By.XPath("//input[contains(@id,'txtMedID')]"));

            Assert.That(medIdField.Displayed, Is.True);

            LogStep("Med Id Validation", "Med Id field displayed");
        }

        [Test]
        public void ValidateIRNFieldDisplayed()
        {
            OpenMSPSupplementalReport();

            var irnField = TestWebDriver.FindElement(
                By.XPath("//input[contains(@id,'txtIRN')]"));

            Assert.That(irnField.Displayed, Is.True);

            LogStep("IRN Validation", "IRN field displayed");
        }

        [Test]
        public void ValidateDisplayRefreshButtonDisplayed()
        {
            OpenMSPSupplementalReport();

            Assert.That(DisplayRefreshReportButton.Displayed, Is.True);

            LogStep("Display Refresh Validation", "Display Refresh button displayed");
        }

        [Test]
        public void ValidateRowsPerPageDropdownDisplayed()
        {
            OpenMSPSupplementalReport();

            Assert.That(PageSizeDropdown.Displayed, Is.True);

            LogStep("Rows Per Page", "Rows Per Page dropdown displayed");
        }

        [Test]
        public void ValidateSearchBoxDisplayed()
        {
            OpenMSPSupplementalReport();

            Assert.That(SearchTextBox.Displayed, Is.True);

            LogStep("Search Box Validation", "Search textbox displayed");
        }

        [Test]
        public void ValidateDisplayColumnsButtonDisplayed()
        {
            OpenMSPSupplementalReport();

            var displayColumns = TestWebDriver.FindElement(
                By.XPath("//button[contains(.,'Display Columns')]"));

            Assert.That(displayColumns.Displayed, Is.True);

            LogStep("Display Columns Validation", "Display Columns button displayed");
        }

        [Test]
        public void ValidateExportButtonDisplayed()
        {
            OpenMSPSupplementalReport();

            var exportButton = TestWebDriver.FindElement(
                By.XPath("//button[contains(.,'Export')]"));

            Assert.That(exportButton.Displayed, Is.True);

            LogStep("Export Validation", "Export button displayed");
        }

        [Test]
        public void ValidateResetFiltersButtonDisplayed()
        {
            OpenMSPSupplementalReport();

            Assert.That(ResetFiltersButton.Displayed, Is.True);

            LogStep("Reset Filters Validation", "Reset Filters button displayed");
        }

        [TearDown]
        public void AfterTest()
        {
            if (_screenshots?.screenShot == null || !_screenshots.screenShot.Any())
                return;

            var screenshots = _screenshots.screenShot
                .Select((screen, index) => new TestScreenshot
                {
                    ID = index + 1,
                    Caption = $"Screenshot_{index + 1}",
                    Screenshot = $"data:image/png;base64,{Convert.ToBase64String(screen)}",
                    TakenAt = DateTime.Now,
                })
                .ToList();

            APIGateway.SaveMethodScreenShots(screenshots);
        }

        public void SaveLog(TestCaseExecutionLog testCaseExecutionLog)
        {
            APIGateway.SaveTestCaseLog(testCaseExecutionLog);
        }
        public IWebElement SidebarMenu
        {
            get
            {
                return TestWebDriver.CreateSmartElement(By.XPath("//button[contains(@class,'hamburger is-closed')]")).Element;
            }
        }
        public void NavigateToReports()
        {
            if (Reports != null)
            {
                Reports.Click();
            }
        }
        public IWebElement Reports
        {
            get
            {
                // Was `//a[@title='Self Service']` - confirmed by direct testing (real
                // NoSuchElementException) this doesn't match the real page; matches
                // TC.PriorAuthSearch's already-working selector for the same element.
                return TestWebDriver.CreateSmartElement(By.XPath($"//a[normalize-space()='Reports']")).Element;

            }
        }
        public IWebElement MSPSupplReport
        {
            get
            {
                return TestWebDriver.CreateSmartElement(By.XPath("//a[@id='ctl00_MainContent_gvMSPSupInfo_ctl02_lbtnReportName']")).Element;
            }
        }
        private string GetAlertTextIfPresent()
        {
            try
            {
                WebDriverWait wait = new WebDriverWait(
                    TestWebDriver,
                    TimeSpan.FromSeconds(5));

                wait.Until(d =>
                {
                    try
                    {
                        d.SwitchTo().Alert();
                        return true;
                    }
                    catch (NoAlertPresentException)
                    {
                        return false;
                    }
                });

                IAlert alert = TestWebDriver.SwitchTo().Alert();

                string text = alert.Text;

                alert.Accept();

                return text;
            }
            catch
            {
                return string.Empty;
            }
        }

        public IWebElement ResultsGrid =>
     TestWebDriver.CreateSmartElement(
         By.Id("table-body"))
     .Element;

        public IList<IWebElement> GridRows =>
            TestWebDriver.FindElements(
                By.XPath("//tbody[@id='table-body']/tr"));

        public IWebElement ReportTitle =>
            TestWebDriver.CreateSmartElement(
                By.Id("reportTitle"))
            .Element;

        public IWebElement DisplayRefreshReportButton =>
            TestWebDriver.CreateSmartElement(
                By.Id("refresh"))
            .Element;

        public IWebElement SearchTextBox =>
            TestWebDriver.CreateSmartElement(
                By.Id("whsearch"))
            .Element;

        public IWebElement PageSizeDropdown =>
            TestWebDriver.CreateSmartElement(
                By.Id("page-size-dropdown"))
            .Element;

        public IWebElement ResetFiltersButton =>
            TestWebDriver.CreateSmartElement(
                By.Id("reset-all-filters"))
            .Element;


        public IWebElement MedIdTextBox =>
    TestWebDriver.CreateSmartElement(
        By.XPath("//input[contains(@id,'txtMedID')]"))
    .Element;

        public IWebElement IRNTextBox =>
            TestWebDriver.CreateSmartElement(
                By.XPath("//input[contains(@id,'txtIRN')]"))
            .Element;
    }

}

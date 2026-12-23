using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.PNMOperationsReport.Pages.AlternativePaymentModel;

namespace TC.PNMOperationsReport.Tests.AlternativePaymentModel
{
    // Smoke test only - no recording/field-level spec exists for this feature yet (only the
    // navigation path: login -> side menu -> "Alternative Payment Model"). This just confirms
    // the page is reachable; expand once a recording/spec is available.
    [TestFixture]
    public class AlternativePaymentModelTests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Alternative Payment Model page is reachable from the side menu")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_APM_01")]
        public async Task SideMenu_OpensAlternativePaymentModel()
        {
            await LoginByAlias("TechAdmin");

            StartLog("TC_APM_01");
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var page = new AlternativePaymentModelPage(TestWebDriver);
            page.OpenSideMenu();
            LogStep("Open side menu", "Side menu opened.");

            page.ClickAlternativePaymentModel();
            LogStep("Click Alternative Payment Model", "Clicked the 'Alternative Payment Model' side menu link.");

            var loaded = page.IsAlternativePaymentModelPageLoaded();
            LogStep("Alternative Payment Model page", $"Loaded: {loaded}, Url={TestWebDriver.Url}");

            if (!loaded)
                Fail($"The Alternative Payment Model page did not load as expected. Url={TestWebDriver.Url}");

            LogStep("Test case executed successfully...!", "Alternative Payment Model page opened successfully.", screenshot: false);
        }

        private void StartLog(string testCaseId)
        {
            _log = new TestCaseExecutionLog
            {
                ExecutionId = ExecutionId,
                TestCaseAssignmentId = TestCaseAssignmentId,
                LogLevel = TestCaseLogLevel.Info,
                ExecutionStatus = ExecutionStatus.InProgress,
            };
            _screenshots = new Screeshots { TestCaseAssignmentId = TestCaseAssignmentId, screenShot = new List<byte[]>() };
        }

        private void Fail(string message)
        {
            LogStep("Test case failed", message, screenshot: false);
            Assert.Fail(message);
        }

        private void LogStep(string stepName, string message, bool screenshot = true)
        {
            _log.StepName = stepName;
            _log.LogMessage = message;
            APIGateway.SaveTestCaseLog(_log);
            if (!screenshot || _screenshots?.screenShot == null) return;
            _screenshots.screenShot.Add(Common.PrintScreenShot(TestWebDriver, stepName));
        }

        [TearDown]
        public void AfterTest()
        {
            if (_screenshots?.screenShot == null || !_screenshots.screenShot.Any() || (_screenshots.TestCaseAssignmentId == 0 && !LocalRun.IsActive))
                return;

            APIGateway.SaveMethodScreenShots(_screenshots.screenShot
                .Select((screen, index) => new TestScreenshot
                {
                    ID = index + 1,
                    TestCaseAssignmentId = _screenshots.TestCaseAssignmentId,
                    Caption = $"Screenshot_{index + 1}",
                    Screenshot = $"data:image/png;base64,{Convert.ToBase64String(screen)}",
                    TakenAt = DateTime.Now,
                })
                .ToList());
        }
    }
}

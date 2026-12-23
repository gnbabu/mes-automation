using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.CorrespondenceSearch.Pages;
using TestDataModels;

namespace TC.CorrespondenceSearch.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(CorrespondenceSearchScenarios))]
    [TestDataNote("Provider", "Provider whose Correspondence Search is opened. Shared by every test case in this class.")]
    public class CorrespondenceSearchTests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Correspondence Search by Correspondence Type returns the expected Subject")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_CORR_01")]
        [TestDataFlow(typeof(CorrespondenceSearchScenarios))]
        [TestDataNote("EnrollmentNotifications", "Positive: Correspondence Type must return a row whose Subject matches ExpectedSubject.")]
        public async Task EnrollmentNotifications_ReturnsExpectedSubject()
        {
            await LoginByAlias("TechAdmin");

            StartLog("TC_CORR_01");
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<CorrespondenceSearchScenarios>();
            var scenario = data.EnrollmentNotifications;

            var steps = new CorrespondenceSearchSteps(TestWebDriver);
            steps.OpenCorrespondenceSearch(data.Provider.ProviderMedicaidId);
            LogStep("Correspondence Search", $"Opened Correspondence Search for provider {data.Provider.ProviderMedicaidId}");

            var outcome = steps.Search(scenario);
            LogStep("Search", $"Correspondence Type={scenario.CorrespondenceType} → {outcome}");

            if (outcome != CorrespondenceSearchOutcome.Found)
                Fail($"Expected a correspondence with subject '{scenario.ExpectedSubject}' for Correspondence Type '{scenario.CorrespondenceType}', but got {outcome}.");

            LogStep("Test case executed successfully...!", $"Correspondence with subject '{scenario.ExpectedSubject}' found for Correspondence Type '{scenario.CorrespondenceType}'.", screenshot: false);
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

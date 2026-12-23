using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.HospiceEnrollment.Pages;
using TestDataModels;

namespace TC.HospiceEnrollment.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(HospiceEnrollmentScenarios))]
    [TestDataNote("Provider", "Provider whose Hospice Enrollment search is opened. Shared by every test case in this class.")]
    public class HospiceEnrollmentTests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Hospice Enrollment: Check Eligibility popup shows recipient information after search")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_HOSPICE_01")]
        [TestDataFlow(typeof(HospiceEnrollmentScenarios))]
        [TestDataNote("CheckEligibility", "Positive: searching the hospice tracking number, opening the enrollment, and searching the Check Eligibility popup must make recipient information available.")]
        public async Task CheckEligibility_ShowsRecipientInformation()
        {
            await LoginByAlias("TechAdmin");

            StartLog("TC_HOSPICE_01");
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<HospiceEnrollmentScenarios>();
            var scenario = data.CheckEligibility;

            var steps = new HospiceEnrollmentSteps(TestWebDriver);
            steps.OpenHospiceSearch(data.Provider.ProviderMedicaidId);
            LogStep("Open Hospice Enrollment", $"Opened Hospice Enrollment search for provider {data.Provider.ProviderMedicaidId}");

            var result = steps.SearchByTrackingNumber(scenario.HospiceTrackingNumber);
            LogStep("Search", $"Hospice Tracking Number={scenario.HospiceTrackingNumber} → {result.Outcome}");

            if (result.Outcome != HospiceSearchOutcome.Found)
                Fail($"Hospice Tracking Number '{scenario.HospiceTrackingNumber}' was not found: {result.Outcome}");

            var opened = steps.OpenEnrollmentRecord(scenario.HospiceTrackingNumber);
            LogStep("Open Enrollment", $"Enrollment record open: {opened}");

            if (!opened)
                Fail($"Hospice enrollment '{scenario.HospiceTrackingNumber}' was found, but its detail panel did not open.");

            var eligibility = steps.CheckEligibility(scenario);
            LogStep("Check Eligibility", $"DOS {scenario.FromDos} - {scenario.ToDos} → Recipient information available: {eligibility.RecipientInfoAvailable} ({eligibility.RecipientSummary})");

            if (!eligibility.RecipientInfoAvailable)
            {
                var detail = eligibility.PopupText.Length > 500 ? eligibility.PopupText[..500] : eligibility.PopupText;
                steps.CloseEligibilityPopup();
                Fail($"Recipient information was not available in the Check Eligibility popup after search. Popup content: {detail}");
            }

            steps.CloseEligibilityPopup();

            LogStep("Test case executed successfully...!", $"Recipient information is available in the Check Eligibility popup for Hospice Tracking Number '{scenario.HospiceTrackingNumber}'.", screenshot: false);

            Assert.Pass($"Test case executed successfully...! Recipient information is available in the Check Eligibility popup for Hospice Tracking Number '{scenario.HospiceTrackingNumber}'.");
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

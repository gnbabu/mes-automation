using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.ClaimsSearch.Pages;
using TestDataModels;

namespace TC.ClaimsSearch.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(ClaimsSearchScenarios))]
    [TestDataNote("Provider", "Provider whose Claims Search is opened. Shared by every test case in this class.")]
    public class ClaimsSearchTests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Search Claims by Payer Name returns the expected claim")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_CLAIMS_01")]
        [TestDataFlow(typeof(ClaimsSearchScenarios))]
        [TestDataNote("ByPayerName", "Positive: Payer Name must return a row whose claim number matches the expected claim.")]
        public async Task ByPayerName_ReturnsExpectedClaim()
        {
            await LoginByAlias("TechAdmin");

            StartLog("TC_CLAIMS_01");
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<ClaimsSearchScenarios>();
            var scenario = data.ByPayerName;

            var steps = new ClaimsSearchSteps(TestWebDriver);
            steps.OpenClaimsSearch(data.Provider.ProviderMedicaidId);
            LogStep("Search Claims", $"Opened Search Claims for provider {data.Provider.ProviderMedicaidId}");

            var result = steps.Search(scenario);
            LogStep("Search", $"Payer={scenario.PayerName} → {result.Outcome}, {result.Rows.Count} row(s)");

            if (result.Outcome != ClaimsSearchOutcome.Found)
                Fail($"No claim found for Payer '{scenario.PayerName}': {result.Outcome}");

            foreach (var row in result.Rows)
                LogStep("Row", string.Join(" | ", row.Select(c => $"{c.Key}: {c.Value}")), screenshot: false);

            var opened = steps.OpenClaim(scenario.ExpectedClaimNumber, scenario.PayerName);
            LogStep("Open Claim", $"Claim '{scenario.ExpectedClaimNumber}' record open: {opened.Opened}, Payer matches: {opened.PayerMatches}");

            if (!opened.Opened)
                Fail($"Claim '{scenario.ExpectedClaimNumber}' was found in the results, but its record did not open.");

            if (!opened.PayerMatches)
                Fail($"Claim '{scenario.ExpectedClaimNumber}' record opened, but its Destination Payer did not match the expected Payer '{scenario.PayerName}'.");

            LogStep("Test case executed successfully...!", $"Claim '{scenario.ExpectedClaimNumber}' found for Payer '{scenario.PayerName}', its record opened, and the opened record's Destination Payer matched.", screenshot: false);

            Assert.Pass($"Test case executed successfully...! Claim {scenario.ExpectedClaimNumber}' found for Payer '{scenario.PayerName}', its record opened, and the opened record's Destination Payer matched.");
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

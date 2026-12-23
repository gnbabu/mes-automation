using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.ProviderSpecialtySearch.Pages;
using TestDataModels;

namespace TC.ProviderSpecialtySearch.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(ProviderSpecialtySearchScenarios))]
    public class ProviderSpecialtySearchTests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Provider Specialty Search by Medicaid ID returns that provider")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_PSS_01")]
        [TestDataFlow(typeof(ProviderSpecialtySearchScenarios))]
        [TestDataNote("ByMedicaidId", "Positive: Medicaid ID must return a row whose Medicaid ID matches exactly.")]
        public async Task ByMedicaidId_ReturnsThatProvider()
        {
            await LoginByAlias("TechAdmin");

            StartLog("TC_PSS_01");
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<ProviderSpecialtySearchScenarios>();
            var scenario = data.ByMedicaidId;

            var steps = new ProviderSpecialtySearchSteps(TestWebDriver);
            steps.OpenProviderSpecialtySearch();
            LogStep("Provider Specialty Search", "Opened Provider Specialty Search");

            var result = steps.Search(scenario);
            LogStep("Search", $"Medicaid ID={scenario.MedicaidId} → {result.Outcome}, {result.Rows.Count} row(s)");

            if (result.Outcome != SpecialtySearchOutcome.Found)
                Fail($"No provider found for Medicaid ID '{scenario.MedicaidId}': {result.Outcome}");

            var matching = result.Rows.Where(r => Cell(r, "Medicaid ID").Equals(scenario.MedicaidId, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var row in result.Rows)
                LogStep($"Row", string.Join(" | ", row.Select(c => $"{c.Key}: {c.Value}")), screenshot: false);

            if (matching.Count == 0)
                Fail($"Medicaid ID '{scenario.MedicaidId}' is not in the {result.Rows.Count} returned row(s).");

            LogStep("Test case executed successfully...!", $"Medicaid ID '{scenario.MedicaidId}' found in Provider Specialty Search results.", screenshot: false);
        }

        private static string Cell(Dictionary<string, string> row, string header) =>
            row.FirstOrDefault(c => c.Key.Equals(header, StringComparison.OrdinalIgnoreCase)).Value ?? "";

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

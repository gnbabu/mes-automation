using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.OrpSearch.Pages;
using TestDataModels;

namespace TC.OrpSearch.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(OrpSearchScenarios))]
    [TestDataNote("Provider", "Provider whose ORP Search is opened. Shared by every test case in this class.")]
    public class OrpSearchTests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Ordering, Referring, & Prescribing Search by NPI and Date of Service returns that provider")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ORP_01")]
        [TestDataFlow(typeof(OrpSearchScenarios))]
        [TestDataNote("ByNpiAndDateOfService", "Positive: NPI + Date of Service must return a row whose NPI matches exactly.")]
        public async Task ByNpiAndDateOfService_ReturnsThatProvider()
        {
            await LoginByAlias("TechAdmin");

            StartLog("TC_ORP_01");
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<OrpSearchScenarios>();
            var scenario = data.ByNpiAndDateOfService;

            var steps = new OrpSearchSteps(TestWebDriver);
            steps.OpenOrpSearch(data.Provider.ProviderMedicaidId);
            LogStep("ORP Search", $"Opened ORP Search for provider {data.Provider.ProviderMedicaidId}");

            var result = steps.Search(scenario);
            LogStep("Search", $"NPI={scenario.Npi}, DOS={scenario.DateOfService:MM/dd/yyyy} → {result.Outcome}, {result.Rows.Count} row(s)");

            if (result.Outcome != OrpSearchOutcome.Found)
                Fail($"No provider found for NPI '{scenario.Npi}': {result.Outcome}");

            var matching = result.Rows.Where(r => Cell(r, "NPI").Equals(scenario.Npi, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var row in result.Rows)
                LogStep("Row", string.Join(" | ", row.Select(c => $"{c.Key}: {c.Value}")), screenshot: false);

            if (matching.Count == 0)
                Fail($"NPI '{scenario.Npi}' is not in the {result.Rows.Count} returned row(s).");

            LogStep("Test case executed successfully...!", $"NPI '{scenario.Npi}' found in ORP Search results.", screenshot: false);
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

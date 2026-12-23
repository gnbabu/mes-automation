using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.RemittanceAdviceSearch.Pages;
using TestDataModels;

namespace TC.RemittanceAdviceSearch.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(RemittanceAdviceScenarios))]
    [TestDataNote("Provider", "Provider whose Remittance Advice search is opened. Shared by every test case in this class.")]
    public class SearchRATests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;
        private SearchRASteps _steps = null!;

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Search Remittance Advice by Payer and RA Number returns that RA")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_RA_01")]
        [TestDataFlow(typeof(RemittanceAdviceScenarios))]
        [TestDataNote("ByPayerAndRaNumber", "Positive: Payer + RA Number must return a row whose RA Number matches exactly.")]
        public async Task ByPayerAndRaNumber_ReturnsThatRA()
        {
            await LoginByAlias("TechAdmin");
            var (scenario, result) = RunSearch("TC_RA_01", d => d.ByPayerAndRaNumber);

            if (result.Outcome != RASearchOutcome.Found)
                Fail($"No RA found for Payer '{scenario.DestinationPayerName}', RA Number '{scenario.RANumber}': {result.Outcome} {result.Message}".Trim());

            var matching = result.Rows.Where(r => Cell(r, "RA Number").Equals(scenario.RANumber, StringComparison.OrdinalIgnoreCase)).ToList();
            foreach (var row in result.Rows)
                LogStep($"RA {Cell(row, "RA Number")}", Describe(row), screenshot: false);

            if (matching.Count == 0)
                Fail($"RA Number '{scenario.RANumber}' is not in the {result.Rows.Count} returned row(s).");

            LogStep("Test case executed successfully...!", $"RA Number '{scenario.RANumber}' found for Payer '{scenario.DestinationPayerName}'.", screenshot: false);
        }

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Unknown RA Number returns no results")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_RA_02")]
        [TestDataFlow(typeof(RemittanceAdviceScenarios))]
        [TestDataNote("UnknownRaNumber", "Negative: an RA Number that doesn't exist must return no matching row.")]
        public async Task UnknownRaNumber_ReturnsNoResults()
        {
            await LoginByAlias("TechAdmin");
            var (scenario, result) = RunSearch("TC_RA_02", d => d.UnknownRaNumber);

            LogStep("Message shown", $"{result.Outcome}: {result.Message}");

            if (result.Outcome == RASearchOutcome.Timeout)
                Fail(result.Message);

            if (result.Outcome == RASearchOutcome.Found)
            {
                var matching = result.Rows.Where(r => Cell(r, "RA Number").Equals(scenario.RANumber, StringComparison.OrdinalIgnoreCase)).ToList();
                foreach (var row in result.Rows)
                    LogStep($"RA {Cell(row, "RA Number")}", Describe(row), screenshot: false);
                if (matching.Count > 0)
                    Fail($"Expected no RA matching '{scenario.RANumber}', but it was returned.");
                LogStep("Test case executed successfully...!",
                    $"No RA matching '{scenario.RANumber}' was returned; the search listed {result.Rows.Count} unrelated row(s).", screenshot: false);
                return;
            }

            if (!string.IsNullOrWhiteSpace(scenario.ExpectedMessage) && !result.Message.Contains(scenario.ExpectedMessage, StringComparison.OrdinalIgnoreCase))
                Fail($"Expected a message containing \"{scenario.ExpectedMessage}\", but the page showed \"{result.Message}\".");

            LogStep("Test case executed successfully...!", $"No results for RA Number '{scenario.RANumber}' as expected: {result.Message}", screenshot: false);
        }

        private (RemittanceAdviceScenario Scenario, RASearchResult Result) RunSearch(string testCaseId, Func<RemittanceAdviceScenarios, RemittanceAdviceScenario> pick)
        {
            StartLog(testCaseId);
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<RemittanceAdviceScenarios>();
            var scenario = pick(data);
            OpenSearchRA(data.Provider.ProviderMedicaidId);

            var result = _steps.Search(scenario);
            LogStep("Search", $"Payer={scenario.DestinationPayerName}, RA Number={scenario.RANumber} → {result.Outcome}, {result.Rows.Count} row(s)");
            return (scenario, result);
        }

        private void OpenSearchRA(string providerMedicaidId)
        {
            _steps = new SearchRASteps(TestWebDriver);
            _steps.OpenSearchRA(providerMedicaidId);
            LogStep("Search RA", $"Opened Search Remittance Advice for provider {providerMedicaidId}");
        }

        private static string Cell(Dictionary<string, string> row, string header) =>
            row.FirstOrDefault(c => c.Key.Equals(header, StringComparison.OrdinalIgnoreCase)).Value ?? "";

        private static string Describe(Dictionary<string, string> row) =>
            string.Join(" | ", row.Select(c => $"{c.Key}: {c.Value}"));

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

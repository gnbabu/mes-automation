using NUnit.Framework;
using OpenQA.Selenium;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.PriorAuthSearch.Pages;
using TestDataModels;

namespace TC.PriorAuthSearch.Tests
{
    // Trimmed to one representative test case for TC.PNMOperationsReport - the full set of
    // positive/negative PA Search scenarios lives in TC.SearchPA.
    [TestFixture]
    [TestDataFlow(typeof(SearchPAScenarios))]
    [TestDataNote("SearchCriteria", "One search per test case: the member to look up and the From/To DOS eligibility window. \"No records returned\" counts as a completed search.")]
    [TestDataNote("SearchCriteria", "Optional. Leave empty to search by Medicaid Billing Number and date of birth only.", Field = "Ssn")]
    public class SearchPATests : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;
        private SearchPASteps _steps = null!;
        private readonly List<string> _captions = new();

        [SetUp]
        public void BeforeTest()
        {
            _screenshots = null;
            _captions.Clear();
        }

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Search by PA number returns exactly that PA and opens it")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_17")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("ByPaNumber", "Positive: exactly the PA number entered must be returned; its link must open the PA.")]
        public async Task ByPaNumber_ReturnsThatPA()
        {
            await LoginByAlias("TechAdmin");
            var (scenario, rows) = RunPositive("TC_SPA_17", d => d.ByPaNumber);
            if (!rows.Any(r => Cell(r, "PA Number").Equals(scenario.PriorAuthorizationNumber, StringComparison.OrdinalIgnoreCase)))
                Fail($"{scenario.PriorAuthorizationNumber} is not in the {rows.Count} returned row(s).");
            var opened = _steps.OpenPa(scenario.PriorAuthorizationNumber);
            var openMessage = opened
                ? $"{scenario.PriorAuthorizationNumber} opened: {TestWebDriver.Url}"
                : $"Opening {scenario.PriorAuthorizationNumber} from the result grid didn't show the PA ({_steps.Page.PageNotice()}).";
            if (!opened && scenario.EnforceFilterMatch)
                Fail(openMessage);
            LogStep("Open PA", opened ? openMessage : $"Not enforced (EnforceFilterMatch is off): {openMessage}");
            LogStep("Test case executed successfully...!", $"{scenario.PriorAuthorizationNumber} found in the search results.", screenshot: false);
        }

        private (SearchPAScenario Scenario, IReadOnlyList<Dictionary<string, string>> Rows) RunPositive(string testCaseId, Func<SearchPAScenarios, SearchPAScenario> pick)
        {
            var (scenario, result) = RunSearch(testCaseId, pick);

            if (result.Outcome == PASearchOutcome.NoResults && scenario.AllowNoResults)
            {
                LogStep("No results", $"'No search results found' for {Filters(scenario)} (allowed for this scenario).");
                return (scenario, result.Rows);
            }
            if (result.Outcome != PASearchOutcome.Found)
                Fail($"No PAs found for {Filters(scenario)}: {result.Outcome} {result.Message}".Trim());

            var mismatches = new List<string>();
            foreach (var row in result.Rows)
            {
                var problems = RowProblems(scenario, row);
                LogStep($"PA {Cell(row, "PA Number")}", Describe(row) + (problems.Count > 0 ? "  ✗ " + string.Join(", ", problems) : ""), screenshot: false);
                if (problems.Count > 0)
                    mismatches.Add($"{Cell(row, "PA Number")} ({string.Join(", ", problems)})");
            }

            var summary = $"{mismatches.Count} of {result.Rows.Count} row(s) don't match {Filters(scenario)}: " + string.Join("; ", mismatches.Take(10)) + (mismatches.Count > 10 ? " …" : "");
            if (mismatches.Count > 0 && scenario.EnforceFilterMatch)
                Fail(summary);
            LogStep("Filter check", mismatches.Count == 0
                ? $"All {result.Rows.Count} row(s) match {Filters(scenario)}."
                : $"Not enforced (EnforceFilterMatch is off): {summary}", screenshot: false);
            return (scenario, result.Rows);
        }

        private (SearchPAScenario Scenario, PASearchResult Result) RunSearch(string testCaseId, Func<SearchPAScenarios, SearchPAScenario> pick)
        {
            StartLog(testCaseId);
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<SearchPAScenarios>();
            var scenario = pick(data);
            OpenSearchPA(data.Provider.ProviderMedicaidId);

            var result = _steps.Search(scenario);
            LogStep("Search", $"{Filters(scenario)} → {result.Outcome}, {result.Rows.Count} row(s)");
            return (scenario, result);
        }

        private void OpenSearchPA(string providerMedicaidId)
        {
            _steps = new SearchPASteps(TestWebDriver);
            _steps.OpenSearchPA(providerMedicaidId);
            LogStep("Search PA", $"Opened Search PA for provider {providerMedicaidId}");
        }

        private static List<string> RowProblems(SearchPAScenario s, Dictionary<string, string> row)
        {
            var problems = new List<string>();
            if (s.ExpectedStatus.Length > 0 && !Cell(row, "Status").Contains(s.ExpectedStatus, StringComparison.OrdinalIgnoreCase))
                problems.Add($"Status {Cell(row, "Status")} ≠ {s.ExpectedStatus}");
            if (s.ExpectedAssignmentTypeCode.Length > 0 && Cell(row, "Assignment Type") != s.ExpectedAssignmentTypeCode)
                problems.Add($"Assignment Type {Cell(row, "Assignment Type")} ≠ {s.ExpectedAssignmentTypeCode} ({s.AssignmentType})");
            if (s.ExpectedProcedurePrefix.Length > 0 && !Cell(row, "Procedure Code").StartsWith(s.ExpectedProcedurePrefix, StringComparison.OrdinalIgnoreCase))
                problems.Add($"Procedure Code {Cell(row, "Procedure Code")} doesn't start with {s.ExpectedProcedurePrefix}");
            if (s.PriorAuthorizationNumber.Length > 0 && !Cell(row, "PA Number").Equals(s.PriorAuthorizationNumber, StringComparison.OrdinalIgnoreCase))
                problems.Add($"PA Number ≠ {s.PriorAuthorizationNumber}");
            if (s.MedicaidBillingNumber.Length > 0 && Cell(row, "Medicaid Billing number") != s.MedicaidBillingNumber)
                problems.Add($"Medicaid Billing Number {Cell(row, "Medicaid Billing number")} ≠ {s.MedicaidBillingNumber}");
            return problems;
        }

        private static string Cell(Dictionary<string, string> row, string header) =>
            row.FirstOrDefault(c => c.Key.Equals(header, StringComparison.OrdinalIgnoreCase)).Value ?? "";

        private static string Describe(Dictionary<string, string> row) =>
            $"{Cell(row, "PA Number")} | {Cell(row, "Medicaid Billing number")} | {Cell(row, "Last Name")}, {Cell(row, "First Name, MI")} | {Cell(row, "Status")} | " +
            $"Proc {Cell(row, "Procedure Code")} | {Cell(row, "PA Effective Date")} – {Cell(row, "PA Expiration Date")} | Type {Cell(row, "Assignment Type")}";

        private static string Filters(SearchPAScenario s)
        {
            var parts = new List<string>();
            void Add(string name, string? value) { if (!string.IsNullOrEmpty(value)) parts.Add($"{name}={value}"); }
            Add("PA", s.PriorAuthorizationNumber);
            Add("MBN", s.MedicaidBillingNumber);
            Add("DOB", SearchPASteps.Format(s.DateOfBirth));
            Add("Status", s.Status);
            Add("Assignment", s.AssignmentType);
            Add("Payer", s.PayerName);
            Add("Effective", SearchPASteps.Format(s.PAEffectiveDate));
            Add("Expiration", SearchPASteps.Format(s.PAExpirationDate));
            Add("MaxRecords", s.MaxRecords);
            return parts.Count > 0 ? string.Join(", ", parts) : "(no filters)";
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
            _captions.Add(stepName);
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
                    Caption = index < _captions.Count ? _captions[index] : $"Screenshot_{index + 1}",
                    Screenshot = $"data:image/png;base64,{Convert.ToBase64String(screen)}",
                    TakenAt = DateTime.Now,
                })
                .ToList());
        }
    }
}

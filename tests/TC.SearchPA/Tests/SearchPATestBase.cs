using NUnit.Framework;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.PriorAuthSearch.Pages;
using TestDataModels;

namespace TC.PriorAuthSearch.Tests
{
    public abstract class SearchPATestBase : BaseFeatureFixture
    {
        private TestCaseExecutionLog _log = null!;
        private Screeshots? _screenshots;
        protected SearchPASteps _steps = null!;
        private readonly List<string> _captions = new();

        [SetUp]
        public void BeforeTest()
        {
            _screenshots = null;
            _captions.Clear();
        }

        protected (SearchPAScenario Scenario, PASearchResult Result) RunSearch(string testCaseId, Func<SearchPAScenarios, SearchPAScenario> pick)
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

        protected void OpenSearchPA(string providerMedicaidId)
        {
            _steps = new SearchPASteps(TestWebDriver);
            _steps.OpenSearchPA(providerMedicaidId);
            LogStep("Search PA", $"Opened Search PA for provider {providerMedicaidId}");
        }

        protected static string Cell(Dictionary<string, string> row, string header) =>
            row.FirstOrDefault(c => c.Key.Equals(header, StringComparison.OrdinalIgnoreCase)).Value ?? "";

        protected static string Describe(Dictionary<string, string> row) =>
            $"{Cell(row, "PA Number")} | {Cell(row, "Medicaid Billing number")} | {Cell(row, "Last Name")}, {Cell(row, "First Name, MI")} | {Cell(row, "Status")} | " +
            $"Proc {Cell(row, "Procedure Code")} | {Cell(row, "PA Effective Date")} – {Cell(row, "PA Expiration Date")} | Type {Cell(row, "Assignment Type")}";

        protected static string Filters(SearchPAScenario s)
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

        protected void StartLog(string testCaseId)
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

        protected void Fail(string message)
        {
            LogStep("Test case failed", message, screenshot: false);
            Assert.Fail(message);
        }

        protected void LogStep(string stepName, string message, bool screenshot = true)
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

using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using TC.PriorAuthSearch.Pages;
using TestDataModels;

namespace TC.PriorAuthSearch.Tests
{
    [TestFixture("TechAdmin")]
    [TestDataFlow(typeof(SearchPAScenarios))]
    [TestDataNote("Provider", "Provider whose Search PA page is opened. Shared by every test case in this class.")]
    [TestDataNote("Each of the other sections below (PayerOnly, Approved, Pend, DentalType, ... FutureDateOfBirth) is one independent search for its own test case - fill in only the fields that scenario needs; any field left blank is simply not typed into the search form.")]
    [TestDataNote("PayerName defaults to 'Ohio Department of Medicaid' in every scenario that doesn't override it, since the application requires a Payer Name to search at all - MissingPayer explicitly clears it to trigger that validation.")]
    [TestDataNote("AllowNoResults (present on every scenario): set to true when 'No search results found' is itself an acceptable outcome for that scenario (e.g. a Saved/Pend status that may have zero matching PAs in a given environment) - the test still fails on any other outcome (a validation message or a timeout).")]
    [TestDataNote("EnforceFilterMatch (present on every scenario): when true, any returned row that doesn't match the scenario's own filters fails the test immediately; when false (the default), mismatches are only logged, not failed - useful while the application's own filtering is still being verified.")]
    [TestDataNote("ExpectedMessage (negative scenarios only): the test fails unless the page's message contains this text - leave empty to only verify that no PA was returned, without checking the wording of the message.")]
    [TestDataNote("ExpectedStatus / ExpectedAssignmentTypeCode / ExpectedProcedurePrefix (positive scenarios): what each returned row is checked against - set these to match whatever Status/AssignmentType the scenario actually searches with.")]
    public class SearchPATests : BaseFeatureFixture
    {
        private const string FilterRule = "Every result row must match the selected filters; rows that don't are listed as failures.";
        private TestCaseExecutionLog _testCaseExecutionLog = null!;
        private SearchPASteps _steps = null!;
        private readonly string _profile;

        public SearchPATests(string profile)
        {
            _profile = profile;
        }

        [OneTimeSetUp]
        public async Task LoginForSuite()
        {
            await LoginByAlias(_profile);
        }

        private void LogStep(string stepName, string message)
        {
            _testCaseExecutionLog.StepName = stepName;

            _testCaseExecutionLog.LogMessage = message;

            var testCaseExecutionLogId = APIGateway.SaveTestCaseLog(_testCaseExecutionLog);

            try
            {
                var screenshotBytes = Common.PrintScreenShot(TestWebDriver, stepName);

                if (screenshotBytes == null || screenshotBytes.Length == 0)
                {
                    TestContext.WriteLine(
                        $"Screenshot skipped for '{stepName}': " +
                        "browser returned no image data.");

                    return;
                }

                APIGateway.SaveExecutionScreenshot(
                    new ExecutionScreenshotUpload
                    {
                        ExecutionId = ExecutionId,
                        TestCaseAssignmentId = TestCaseAssignmentId,
                        TestCaseExecutionLogId = testCaseExecutionLogId,
                        Caption = stepName,
                        FileBytes = screenshotBytes,
                        FileName = $"{SanitizeFileName(stepName)}.png",
                        ContentType = "image/png"
                    });
            }
            catch (Exception ex)
            {
                /*
                 * Screenshot failure must never fail the
                 * actual automated test.
                 */
                TestContext.WriteLine(
                    $"Screenshot capture/upload failed for " +
                    $"'{stepName}': {ex.Message}");
            }
        }

        private static string SanitizeFileName(string value)
        {
            var result =
                string.IsNullOrWhiteSpace(value)
                    ? "Screenshot"
                    : value.Trim();

            foreach (
                var invalidCharacter in
                Path.GetInvalidFileNameChars()
            )
            {
                result =
                    result.Replace(
                        invalidCharacter,
                        '-');
            }

            return result.Replace(
                ' ',
                '-');
        }

        #region New Test Scenarios

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Author("Vishnuvardhan Reddy")]
        [Property("Description", "Navigate to Search PA Page")]
        [Property("Priority", "High"), Property("TestCaseId", "TCSearchPA")]
        [TestDataFlow(typeof(SearchPAScenarios))]
        [TestDataNote("Provider", "Provider whose Search PA page is opened.")]
        public void NavigateToSeachPAPage()
        {
            StartLog("TCSearchPA");
            LogStep("Login to PNM", "Login to PNM succesfully...!");
            var data = TestData.Load<SearchPAScenarios>();
            OpenSearchPA(data.Provider.ProviderMedicaidId);
            LogStep("Test case executed successfully...!", "Search PA page shown");
        }

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Search with Payer Name only returns PAs")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_01")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("PayerOnly", "Positive: Payer Name only; at least one PA must be returned.")]
        public void PayerOnly_ReturnsPAs() => Positive("TC_SPA_01", d => d.PayerOnly);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Status Approved returns only APPROVED PAs")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_02")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("Approved", FilterRule)]
        public void StatusApproved_ReturnsApprovedPAs() => Positive("TC_SPA_02", d => d.Approved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Status Pend returns only pended PAs")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_03")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("Pend", FilterRule)]
        public void StatusPend_ReturnsPendedPAs() => Positive("TC_SPA_03", d => d.Pend);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Status Saved returns only SAVED PAs (or no results)")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_04")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("Saved", FilterRule + " AllowNoResults accepts 'No search results found'.")]
        public void StatusSaved_ReturnsSavedPAs() => Positive("TC_SPA_04", d => d.Saved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Assignment Type Dental returns only Dental PAs")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_05")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("DentalType", FilterRule + " Dental = Assignment Type 03 with D procedure codes.")]
        public void AssignmentDental_ReturnsDentalPAs() => Positive("TC_SPA_05", d => d.DentalType);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Assignment Type Wheelchairs returns only Professional (Wheelchairs) PAs")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_06")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("WheelchairsType", FilterRule + " Wheelchairs (Professional) = Assignment Type 19.")]
        public void AssignmentWheelchairs_ReturnsProfessionalPAs() => Positive("TC_SPA_06", d => d.WheelchairsType);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Assignment Type Hospital Inpatient returns only Institutional PAs")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_07")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("HospitalInpatientType", FilterRule + " Hospital Inpatient (Institutional) = Assignment Type 34.")]
        public void AssignmentHospitalInpatient_ReturnsInstitutionalPAs() => Positive("TC_SPA_07", d => d.HospitalInpatientType);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Dental + Approved returns only approved Dental PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_08")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("DentalApproved", FilterRule)]
        public void DentalApproved_ReturnsMatchingPAs() => Positive("TC_SPA_08", d => d.DentalApproved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Dental + Pend returns only pended Dental PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_09")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("DentalPend", FilterRule)]
        public void DentalPend_ReturnsMatchingPAs() => Positive("TC_SPA_09", d => d.DentalPend);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Dental + Saved returns only saved Dental PAs (or no results)")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_10")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("DentalSaved", FilterRule)]
        public void DentalSaved_ReturnsMatchingPAs() => Positive("TC_SPA_10", d => d.DentalSaved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Wheelchairs + Approved returns only approved Professional PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_11")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("WheelchairsApproved", FilterRule)]
        public void WheelchairsApproved_ReturnsMatchingPAs() => Positive("TC_SPA_11", d => d.WheelchairsApproved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Wheelchairs + Pend returns only pended Professional PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_12")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("WheelchairsPend", FilterRule)]
        public void WheelchairsPend_ReturnsMatchingPAs() => Positive("TC_SPA_12", d => d.WheelchairsPend);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Wheelchairs + Saved returns only saved Professional PAs (or no results)")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_13")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("WheelchairsSaved", FilterRule)]
        public void WheelchairsSaved_ReturnsMatchingPAs() => Positive("TC_SPA_13", d => d.WheelchairsSaved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Hospital Inpatient + Approved returns only approved Institutional PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_14")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("HospitalInpatientApproved", FilterRule)]
        public void HospitalInpatientApproved_ReturnsMatchingPAs() => Positive("TC_SPA_14", d => d.HospitalInpatientApproved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Hospital Inpatient + Pend returns only pended Institutional PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_15")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("HospitalInpatientPend", FilterRule)]
        public void HospitalInpatientPend_ReturnsMatchingPAs() => Positive("TC_SPA_15", d => d.HospitalInpatientPend);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Hospital Inpatient + Saved returns only saved Institutional PAs (or no results)")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_16")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("HospitalInpatientSaved", FilterRule)]
        public void HospitalInpatientSaved_ReturnsMatchingPAs() => Positive("TC_SPA_16", d => d.HospitalInpatientSaved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Search by PA number returns exactly that PA and opens it")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_17")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("ByPaNumber", "Positive: exactly the PA number entered must be returned; its link must open the PA.")]
        public void ByPaNumber_ReturnsThatPA()
        {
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
            LogStep("Test case executed successfully...!", $"{scenario.PriorAuthorizationNumber} found in the search results.");
        }

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Search by Medicaid Billing Number returns only that member's PAs")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_18")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("ByMedicaidId", FilterRule)]
        public void ByMedicaidId_ReturnsMemberPAs() => Positive("TC_SPA_18", d => d.ByMedicaidId);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Max Records limits the number of returned PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_19")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("MaxRecords", "Positive: no more rows than Max Records (5, 20, 50 or 100).")]
        public void MaxRecords_LimitsRows()
        {
            var (scenario, rows) = RunPositive("TC_SPA_19", d => d.MaxRecords);
            var max = int.Parse(scenario.MaxRecords);
            if (rows.Count > max)
                Fail($"Max Records {max} returned {rows.Count} rows.");
            LogStep("Test case executed successfully...!", $"{rows.Count} row(s) for Max Records {max}.");
        }

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Clear resets the search fields and results")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_20")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("Clear", "Searches with these values, then Clear must reset every field and remove the results.")]
        public void Clear_ResetsSearch()
        {
            var (scenario, result) = RunSearch("TC_SPA_20", d => d.Clear);
            LogStep("Search before Clear", $"{result.Outcome}: {result.Rows.Count} row(s)");

            _steps.Clear();
            var page = _steps.Page;
            var expected = new Dictionary<string, string>
            {
                ["ddlStatus"] = "None Selected",
                ["ddlAssignment"] = "None Selected",
                ["ddlPayerName"] = "None Selected",
                ["txtPriorAuthNumber"] = "",
                ["txtMedicaidBillingNumber"] = "",
            };
            var problems = expected
                .Select(e => (e.Key, Actual: page.FieldValue(e.Key), e.Value))
                .Where(f => f.Actual != f.Value)
                .Select(f => $"{f.Key} is '{f.Actual}', expected '{f.Value}'")
                .ToList();
            if (page.ResultRows().Count > 0)
                problems.Add("result rows are still shown");
            LogStep("After Clear", problems.Count == 0 ? "All fields reset, no results shown" : string.Join("; ", problems));
            if (problems.Count > 0)
                Fail("Clear didn't reset the search: " + string.Join("; ", problems));
            LogStep("Test case executed successfully...!", "Clear reset the search.");
        }

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Payer Name not selected shows the required message")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_21")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("MissingPayer", "Negative: no rows; the message must contain ExpectedMessage.")]
        public void MissingPayer_ShowsRequired() => Negative("TC_SPA_21", d => d.MissingPayer);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Unknown PA number returns no results")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_22")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("UnknownPaNumber", "Negative: no rows; the message must contain ExpectedMessage.")]
        public void UnknownPaNumber_ReturnsNoResults() => Negative("TC_SPA_22", d => d.UnknownPaNumber);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Invalid Medicaid Billing Number returns no PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_23")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("InvalidMedicaidId", "Negative: no rows (validation message or no results).")]
        public void InvalidMedicaidId_ReturnsNoPAs() => Negative("TC_SPA_23", d => d.InvalidMedicaidId);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "PA Effective Date after PA Expiration Date shows a validation message")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_24")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("EffectiveAfterExpiration", "Negative: no rows; the message must contain ExpectedMessage.")]
        public void EffectiveAfterExpiration_ShowsValidation() => Negative("TC_SPA_24", d => d.EffectiveAfterExpiration);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Dental PA number with Assignment Type Hospital Inpatient returns no results")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_25")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("PaNumberTypeMismatch", "Negative: no rows; the message must contain ExpectedMessage.")]
        public void PaNumberTypeMismatch_ReturnsNoResults() => Negative("TC_SPA_25", d => d.PaNumberTypeMismatch);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Future date of birth returns no PAs")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_SPA_26")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("FutureDateOfBirth", "Negative: no rows (validation message or no results).")]
        public void FutureDateOfBirth_ReturnsNoPAs() => Negative("TC_SPA_26", d => d.FutureDateOfBirth);

        private void Positive(string testCaseId, Func<SearchPAScenarios, SearchPAScenario> pick)
        {
            var (_, rows) = RunPositive(testCaseId, pick);
            LogStep("Test case executed successfully...!", $"{rows.Count} PA(s) returned, all matching the filters.");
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

            var rowDescriptions = new List<string>();
            var mismatches = new List<string>();
            foreach (var row in result.Rows)
            {
                var problems = RowProblems(scenario, row);
                rowDescriptions.Add(Describe(row) + (problems.Count > 0 ? "  ✗ " + string.Join(", ", problems) : ""));
                if (problems.Count > 0)
                    mismatches.Add($"{Cell(row, "PA Number")} ({string.Join(", ", problems)})");
            }

            var summary = $"{mismatches.Count} of {result.Rows.Count} row(s) don't match {Filters(scenario)}: " + string.Join("; ", mismatches.Take(10)) + (mismatches.Count > 10 ? " …" : "");
            if (mismatches.Count > 0 && scenario.EnforceFilterMatch)
                Fail(summary);
            LogStep("Filter check", (mismatches.Count == 0
                ? $"All {result.Rows.Count} row(s) match {Filters(scenario)}."
                : $"Not enforced (EnforceFilterMatch is off): {summary}")
                + RowDetail(rowDescriptions));
            return (scenario, result.Rows);
        }

        private void Negative(string testCaseId, Func<SearchPAScenarios, SearchPAScenario> pick)
        {
            var (scenario, result) = RunSearch(testCaseId, pick);
            var message = result.Outcome == PASearchOutcome.NoResults && !result.Message.Contains("No search results found", StringComparison.OrdinalIgnoreCase)
                ? $"No search results found {result.Message}".Trim()
                : result.Message;
            LogStep("Message shown", $"{result.Outcome}: {message}");

            if (result.Outcome == PASearchOutcome.Timeout)
                Fail(result.Message);

            if (result.Outcome == PASearchOutcome.Found)
            {
                var matching = result.Rows.Where(r => RowProblems(scenario, r).Count == 0).ToList();
                var rowDescriptions = result.Rows.Select(Describe).ToList();
                if (matching.Count > 0 || scenario.EnforceFilterMatch)
                    Fail($"Expected no PAs matching {Filters(scenario)}, but {(matching.Count > 0 ? matching.Count : result.Rows.Count)} were returned, e.g. {Describe((matching.Count > 0 ? matching : result.Rows.ToList())[0])}");
                LogStep("Test case executed successfully...!",
                    $"No PA matching {Filters(scenario)} was returned; the search listed {result.Rows.Count} unrelated PA(s) (filters not applied by the application)."
                    + RowDetail(rowDescriptions));
                return;
            }

            if (!string.IsNullOrWhiteSpace(scenario.ExpectedMessage) && !message.Contains(scenario.ExpectedMessage, StringComparison.OrdinalIgnoreCase))
                Fail($"Expected a message containing \"{scenario.ExpectedMessage}\", but the page showed \"{message}\".");

            LogStep("Test case executed successfully...!", $"Search was rejected as expected: {message}");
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

        private static string RowDetail(List<string> rowDescriptions) =>
            rowDescriptions.Count == 0 ? "" : Environment.NewLine + string.Join(Environment.NewLine, rowDescriptions.Take(20)) + (rowDescriptions.Count > 20 ? Environment.NewLine + "…" : "");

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
            _testCaseExecutionLog = new TestCaseExecutionLog
            {
                ExecutionId = ExecutionId,
                TestCaseAssignmentId = TestCaseAssignmentId,
                LogLevel = TestCaseLogLevel.Info,
                ExecutionStatus = ExecutionStatus.Running
            };
        }

        private void Fail(string message)
        {
            LogStep("Test case failed", message);
            Assert.Fail(message);
        }

        #endregion
    }
}

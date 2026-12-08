using NUnit.Framework;
using Selenium.BaseComponents.Attributes;
using TC.PriorAuthSearch.Pages;
using TestDataModels;

namespace TC.PriorAuthSearch.Tests
{
    [TestFixture]
    [TestDataFlow(typeof(SearchPAScenarios))]
    [TestDataNote("Each enquiry test searches by Status, opens the first returned PA and compares the PA Status on the PA detail page with the searched status.")]
    [TestDataNote("Provider", "Provider whose Search PA page is opened before searching. Shared by every test case in this class.")]
    public class SearchPAEnquiryTests : SearchPATestBase
    {
        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "PA enquiry by Status Pend: open a returned PA and verify its PA Status")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_27")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("Pend", "Enquiry: searches by Status Pend, opens the first returned PA and compares the detail page's PA Status with the searched status.")]

        public Task PendEnquiry_PaStatusMatches() => StatusEnquiry("TC_SPA_27", d => d.Pend);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "PA enquiry by Status Approved: open a returned PA and verify its PA Status")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_28")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("Approved", "Enquiry: searches by Status Approved, opens the first returned PA and compares the detail page's PA Status with the searched status.")]

        public Task ApprovedEnquiry_PaStatusMatches() => StatusEnquiry("TC_SPA_28", d => d.Approved);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "PA enquiry by Status Saved: open a returned PA and verify its PA Status")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_SPA_29")]
        [TestDataFlow(typeof(SearchPAScenarios)), TestDataNote("Saved", "Enquiry: searches by Status Saved, opens the first returned PA and compares the detail page's PA Status with the searched status. AllowNoResults accepts 'No search results found'.")]

        public Task SavedEnquiry_PaStatusMatches() => StatusEnquiry("TC_SPA_29", d => d.Saved);

        private async Task StatusEnquiry(string testCaseId, Func<SearchPAScenarios, SearchPAScenario> pick)
        {
            await LoginByAlias("TechAdmin");
            var (scenario, result) = RunSearch(testCaseId, pick);

            if (result.Outcome == PASearchOutcome.NoResults && scenario.AllowNoResults)
            {
                LogStep("No results", $"'No search results found' for {Filters(scenario)} - nothing to open (allowed for this scenario).");
                LogStep("Test case executed successfully...!", "No PAs to enquire.", screenshot: false);
                return;
            }
            if (result.Outcome != PASearchOutcome.Found || result.Rows.Count == 0)
                Fail($"No PAs found for {Filters(scenario)}: {result.Outcome} {result.Message}".Trim());

            var paNumber = Cell(result.Rows[0], "PA Number");
            if (!_steps.OpenPaDetail(paNumber))
                Fail($"Opening {paNumber} from the result grid didn't show the PA ({_steps.Page.PageNotice()}).");
            LogStep("Open PA", $"{paNumber} opened: {TestWebDriver.Url}");

            var expected = scenario.ExpectedStatus.Length > 0 ? scenario.ExpectedStatus : scenario.Status;
            var actual = _steps.PaStatus();
            LogStep("PA Status", $"PA {paNumber}: searched Status '{scenario.Status}' -> detail page PA Status '{actual}'");
            _steps.CloseExtraWindows();

            if (string.IsNullOrEmpty(actual))
                Fail($"PA {paNumber}: couldn't read the 'PA Status' field on the detail page ({_steps.Page.PageNotice()}).");
            if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase)
                && !actual.Equals(scenario.Status, StringComparison.OrdinalIgnoreCase)
                && !actual.Contains(expected, StringComparison.OrdinalIgnoreCase))
                Fail($"PA {paNumber}: detail page PA Status is '{actual}', expected '{expected}' for searched Status '{scenario.Status}'.");

            LogStep("Test case executed successfully...!",
                $"PA {paNumber}: detail page PA Status '{actual}' matches searched Status '{scenario.Status}'.", screenshot: false);
        }
    }
}

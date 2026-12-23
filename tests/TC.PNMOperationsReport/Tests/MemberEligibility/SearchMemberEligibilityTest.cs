using NUnit.Framework;
using OpenQA.Selenium;
using Selenium.BaseComponents.Attributes;
using Selenium.BaseComponents.Pages;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using System.Globalization;
using TC.MemberEligibilitySearch.Pages;
using TestDataModels;

namespace TC.MemberEligibilitySearch.Tests
{
    // Trimmed to one representative test case for TC.PNMOperationsReport - the full set of
    // positive/negative Member Eligibility scenarios lives in TC.SearchEligibility.
    [TestFixture]
    [TestDataFlow(typeof(TestDataModels.MemberEligibilitySearch))]
    [TestDataNote("SearchCriteria", "One search per test case: the member to look up and the From/To DOS eligibility window. \"No records returned\" counts as a completed search.")]
    [TestDataNote("SearchCriteria", "Optional. Leave empty to search by Medicaid Billing Number and date of birth only.", Field = "Ssn")]
    public class SearchMemberEligibilityTest : BaseFeatureFixture
    {
        private EligibilitySearchSteps _steps = null!;

        private void LogStep(string stepName, string message)
        {
            var executionLog = new TestCaseExecutionLog
            {
                ExecutionId = ExecutionId,
                ExecutionTestCaseId = ExecutionTestCaseId,
                TestCaseAssignmentId = TestCaseAssignmentId,
                WorkflowLeaseToken = WorkflowLeaseToken,

                StepName = stepName,
                LogMessage = message,

                LogLevel = TestCaseLogLevel.Pass,
                ExecutionStatus = ExecutionStatus.Completed
            };

            var testCaseExecutionLogId =
                APIGateway.SaveTestCaseLog(executionLog);

            try
            {
                var screenshotBytes =
                    Common.PrintScreenShot(
                        TestWebDriver,
                        stepName);

                if (screenshotBytes == null ||
                    screenshotBytes.Length == 0)
                {
                    TestContext.WriteLine(
                        $"Screenshot skipped for '{stepName}': " +
                        "browser returned no image data.");

                    return;
                }

                var screenshotId =
                    APIGateway.SaveExecutionScreenshot(
                        new ExecutionScreenshotUpload
                        {
                            ExecutionId = ExecutionId,

                            // REQUIRED for Release/Test Suite execution
                            ExecutionTestCaseId = ExecutionTestCaseId,

                            TestCaseAssignmentId = TestCaseAssignmentId,

                            // REQUIRED for workflow execution
                            WorkflowLeaseToken = WorkflowLeaseToken,

                            TestCaseExecutionLogId =
                                testCaseExecutionLogId,

                            Caption = stepName,
                            FileBytes = screenshotBytes,
                            FileName =
                                $"{SanitizeFileName(stepName)}.png",
                            ContentType = "image/png"
                        });

                if (!screenshotId.HasValue)
                {
                    TestContext.WriteLine(
                        $"Screenshot upload failed for '{stepName}'.");
                }
            }
            catch (Exception ex)
            {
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

        [Test, Category("IntegrationTests"), CancelAfter(900000)]
        [Property("Description", "Search member eligibility by Medicaid Billing Number, date of birth and dates of service")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ELIG_01")]
        [TestDataFlow(typeof(TestDataModels.MemberEligibilitySearch))]
        [TestDataNote("SearchCriteria", "One search per test case: the member to look up and the From/To DOS eligibility window. \"No records returned\" counts as a completed search.")]
        [TestDataNote("SearchCriteria", "Optional. Leave empty to search by Medicaid Billing Number and date of birth only.", Field = "Ssn")]
        [RequiredLogin("TechAdmin")]
        public async Task SearchMemberEligibility()
        {
            await LoginByAlias("TechAdmin");
            LogStep("Login to PNM", "Login to PNM succesfully...!");

            var data = TestData.Load<TestDataModels.MemberEligibilitySearch>("SearchCriteria");
            Assert.That(data.SearchCriteria?.MedicaidBillingNumber, Is.Not.Null.And.Not.Empty,
                "Enter a Medicaid Billing Number in the SearchCriteria section of the test data.");
            var criteria = data.SearchCriteria!;

            var result = OpenAndSearch(data.Provider.ProviderMedicaidId, new EligibilityScenario
            {
                MedicaidBillingNumber = criteria.MedicaidBillingNumber,
                Ssn = criteria.Ssn ?? "",
                DateOfBirth = criteria.DateOfBirth,
                FromDateOfService = criteria.FromDateOfService,
                ToDateOfService = criteria.ToDateOfService,
            });

            if (result.Outcome == EligibilityOutcome.Found)
            {
                _steps.ExpandAllSections(section => LogStep(section.Title, section.Summary()));
            }
            else if (result.Outcome == EligibilityOutcome.Error && result.Message.Contains("No records returned", StringComparison.OrdinalIgnoreCase))
            {
                LogStep($"Member {criteria.MedicaidBillingNumber}", $"Search completed with no eligibility records: {result.Message}");
            }
            else
            {
                Fail($"Eligibility search failed: {criteria.MedicaidBillingNumber}: {result.Outcome}: {result.Message}");
            }

            LogStep("Test case executed successfully...!", $"Eligibility search completed for {criteria.MedicaidBillingNumber}");
        }

        private EligibilitySearchResult OpenAndSearch(string providerMedicaidId, EligibilityScenario scenario)
        {
            _steps = new EligibilitySearchSteps(TestWebDriver);
            _steps.OpenSearchEligibility(providerMedicaidId);
            LogStep("Search Eligibility", $"Opened Search Eligibility for provider {providerMedicaidId}");

            var result = _steps.Search(scenario);
            LogStep("Search", $"Medicaid ID '{scenario.MedicaidBillingNumber}', DOB '{EligibilitySearchSteps.Format(scenario.DateOfBirth)}', " +
                              $"DOS '{EligibilitySearchSteps.Format(scenario.FromDateOfService)}' - '{EligibilitySearchSteps.Format(scenario.ToDateOfService)}' → {result.Outcome}");
            return result;
        }

        private void Fail(string message)
        {
            //LogStep("Test case failed", message);
            Assert.Fail(message);
        }
    }
}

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

        
        #region New Test Scenarios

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

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Recorded working member 910002341162 returns recipient and plan records")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ELIG_02")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("Baseline", "Positive: known working member from the recorded search. DOS window 10/07/2026 - 10/08/2026, SSN empty.")]
        [RequiredLogin("TechAdmin")]
        public Task Baseline_RecordedMember_ReturnsRecords() =>
            Positive(
                "TC_ELIG_02",
                "Baseline",
                d => d.Baseline);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Member 910000710376 returns recipient and plan records")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ELIG_03")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("Member1", "Positive: recipient information must match the member and BENEFIT/ASSIGNMENT PLAN(S) must have at least one row. All other sections are logged.")]
        [RequiredLogin("TechAdmin")]
        public Task Member1_ReturnsRecords() =>
            Positive(
                "TC_ELIG_03",
                "Member1",
                d => d.Member1);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Member 910000710376 returns recipient and plan records")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ELIG_04")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("Member2", "Positive: recipient information must match the member and BENEFIT/ASSIGNMENT PLAN(S) must have at least one row.")]
        [RequiredLogin("TechAdmin")]
        public Task Member2_ReturnsRecords() =>
            Positive(
                "TC_ELIG_04",
                "Member2",
                d => d.Member2);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Member 109596526399 returns recipient and plan records")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ELIG_05")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("Member3", "Positive: recipient information must match the member and BENEFIT/ASSIGNMENT PLAN(S) must have at least one row.")]
        [RequiredLogin("TechAdmin")]
        public Task Member3_ReturnsRecords() =>
            Positive(
                "TC_ELIG_05",
                "Member3",
                d => d.Member3);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Member 109596526399 returns recipient and plan records")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_ELIG_06")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("Member4", "Positive: recipient information must match the member and BENEFIT/ASSIGNMENT PLAN(S) must have at least one row.")]
        [RequiredLogin("TechAdmin")]
        public Task Member4_ReturnsRecords() =>
            Positive(
                "TC_ELIG_06",
                "Member4",
                d => d.Member4);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Unknown Medicaid ID shows an error and no recipient information")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_ELIG_07")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("UnknownMedicaidId", "Negative: the page message must contain ExpectedMessage.")]
        [RequiredLogin("TechAdmin")]
        public Task UnknownMedicaidId_ShowsError() =>
            Negative(
                "TC_ELIG_07",
                "UnknownMedicaidId",
                d => d.UnknownMedicaidId);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Valid Medicaid ID with a wrong date of birth shows an error")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_ELIG_08")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("WrongDateOfBirth", "Negative: the page message must contain ExpectedMessage.")]
        [RequiredLogin("TechAdmin")]
        public Task WrongDateOfBirth_ShowsError() =>
            Negative(
                "TC_ELIG_08",
                "WrongDateOfBirth",
                d => d.WrongDateOfBirth);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Missing Medicaid ID and SSN shows a validation message")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_ELIG_09")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("MissingMedicaidId", "Negative: ExpectedMessage is the page's own validator text.")]
        [RequiredLogin("TechAdmin")]
        public Task MissingMedicaidId_ShowsValidation() =>
            Negative(
                "TC_ELIG_09",
                "MissingMedicaidId",
                d => d.MissingMedicaidId);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Missing date of birth shows a validation message")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_ELIG_10")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("MissingDateOfBirth", "Negative: ExpectedMessage is the page's own validator text.")]
        [RequiredLogin("TechAdmin")]
        public Task MissingDateOfBirth_ShowsValidation() =>
            Negative(
                "TC_ELIG_10",
                "MissingDateOfBirth",
                d => d.MissingDateOfBirth);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "From date of service after To date of service shows a validation message")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_ELIG_11")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("FromAfterToDos", "Negative: ExpectedMessage is the page's own validator text.")]
        [RequiredLogin("TechAdmin")]
        public Task FromDosAfterToDos_ShowsValidation() =>
            Negative(
                "TC_ELIG_11",
                "FromAfterToDos",
                d => d.FromAfterToDos);

        [Test, Category("IntegrationTests"), CancelAfter(600000)]
        [Property("Description", "Invalid Medicaid ID format shows a validation message")]
        [Property("Priority", "Medium"), Property("TestCaseId", "TC_ELIG_12")]
        [TestDataFlow(typeof(MemberEligibilityScenarios))]
        [TestDataNote("InvalidMedicaidIdFormat", "Negative: ExpectedMessage is the page's own validator text.")]
        [RequiredLogin("TechAdmin")]
        public Task InvalidMedicaidIdFormat_ShowsValidation() =>
            Negative(
                "TC_ELIG_12",
                "InvalidMedicaidIdFormat",
                d => d.InvalidMedicaidIdFormat);

        private async Task Positive(
            string testCaseId,
            string scenarioPath,
            Func<MemberEligibilityScenarios, EligibilityScenario> pick)
        {
            var (scenario, result) = await RunScenario(
                testCaseId,
                scenarioPath,
                pick);

            if (result.Outcome != EligibilityOutcome.Found)
            {
                Fail(
                    $"Expected eligibility records for " +
                    $"{scenario.MedicaidBillingNumber}, " +
                    $"but got {result.Outcome}: {result.Message}");
            }

            var sections = _steps.ExpandAllSections(
                section => LogStep(
                    section.Title,
                    section.Summary()));

            var all = new EligibilitySearchResult
            {
                Outcome = result.Outcome,
                Sections = sections
            };

            var recipient = all.Section("RECIPIENT");
            var plans = all.Section("BENEFIT");

            var problems = new List<string>();

            if (recipient == null)
            {
                problems.Add(
                    "RECIPIENT INFORMATION section not found");
            }
            else
            {
                if (recipient.Value("Medicaid Billing") !=
                    scenario.MedicaidBillingNumber)
                {
                    problems.Add(
                        $"recipient Medicaid Billing Number is " +
                        $"'{recipient.Value("Medicaid Billing")}', " +
                        $"expected {scenario.MedicaidBillingNumber}");
                }

                var dob = EligibilitySearchSteps.Format(
                    scenario.DateOfBirth);

                if (!string.IsNullOrEmpty(dob) &&
                    recipient.Value("Date of Birth") != dob)
                {
                    problems.Add(
                        $"recipient date of birth is " +
                        $"'{recipient.Value("Date of Birth")}', " +
                        $"expected {dob}");
                }

                if (recipient.Value("Last Name").Length == 0)
                {
                    problems.Add(
                        "recipient last name is empty");
                }

                if (recipient.Value("First Name").Length == 0)
                {
                    problems.Add(
                        "recipient first name is empty");
                }
            }

            if (plans == null || plans.Rows.Count == 0)
            {
                problems.Add(
                    "no BENEFIT/ASSIGNMENT PLAN(S) records were returned");
            }

            if (problems.Count > 0)
            {
                Fail(
                    "Eligibility records check failed: " +
                    string.Join("; ", problems));
            }

            LogStep(
                "Test case executed successfully...!",
                $"{scenario.MedicaidBillingNumber}: " +
                $"{recipient!.Value("Last Name")}, " +
                $"{recipient.Value("First Name")} found with " +
                $"{plans!.Rows.Count} benefit/assignment " +
                $"plan record(s); {sections.Count} section(s) read.");
        }

        private async Task Negative(
    string testCaseId,
    string scenarioPath,
    Func<MemberEligibilityScenarios, EligibilityScenario> pick)
        {
            var (scenario, result) = await RunScenario(
                testCaseId,
                scenarioPath,
                pick);

            if (result.Outcome == EligibilityOutcome.Found)
            {
                Fail(
                    $"Expected an error or validation message, " +
                    $"but recipient information was shown for " +
                    $"'{scenario.MedicaidBillingNumber}'.");
            }

            if (result.Outcome == EligibilityOutcome.Timeout)
            {
                Fail(result.Message);
            }

            LogStep(
                "Message shown",
                $"{result.Outcome}: {result.Message}");

            if (!string.IsNullOrWhiteSpace(scenario.ExpectedMessage) &&
                !result.Message.Contains(
                    scenario.ExpectedMessage,
                    StringComparison.OrdinalIgnoreCase))
            {
                Fail(
                    $"Expected a message containing " +
                    $"\"{scenario.ExpectedMessage}\", " +
                    $"but the page showed \"{result.Message}\".");
            }

            LogStep(
                "Test case executed successfully...!",
                $"Search was rejected as expected: {result.Message}");
        }

        private async Task<(
            EligibilityScenario Scenario,
            EligibilitySearchResult Result)> RunScenario(
            string testCaseId,
            string scenarioPath,
            Func<MemberEligibilityScenarios, EligibilityScenario> pick)
        {
            await LoginByAlias("TechAdmin");

            LogStep(
                "Login to PNM",
                "Login to PNM successfully...!");

            /*
             * Load only the selected scenario with
             * its configured Test Data Pool settings.
             *
             * Other scenarios remain unchanged.
             */
            var data = TestData.Load<MemberEligibilityScenarios>(
                scenarioPath);

            var scenario = pick(data);

            return (
                scenario,
                OpenAndSearch(
                    data.Provider.ProviderMedicaidId,
                    scenario)
            );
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

        #endregion

    }
}

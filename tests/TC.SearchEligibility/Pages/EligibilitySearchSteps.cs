using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;
using System.Globalization;
using TestDataModels;

namespace TC.MemberEligibilitySearch.Pages
{
    public enum EligibilityOutcome { Found, Error, Validation, Timeout }

    public class EligibilitySearchResult
    {
        public EligibilityOutcome Outcome { get; init; }
        public string Message { get; init; } = "";
        public IReadOnlyList<EligibilitySection> Sections { get; init; } = Array.Empty<EligibilitySection>();

        public EligibilitySection? Section(string titleContains) =>
            Sections.FirstOrDefault(s => s.Title.Contains(titleContains, StringComparison.OrdinalIgnoreCase));
    }

    public class EligibilitySection
    {
        public int Index { get; set; }
        public string Title { get; set; } = "";
        public bool Expanded { get; set; }
        public List<EligibilityField> Fields { get; set; } = new();
        public List<string> Rows { get; set; } = new();
        public string Text { get; set; } = "";

        public string Value(string nameContains) =>
            Fields.FirstOrDefault(f => f.Name.Contains(nameContains, StringComparison.OrdinalIgnoreCase))?.Value ?? "";

        public string Summary()
        {
            var parts = Fields.Where(f => f.Value.Length > 0).Select(f => $"{f.Name}: {f.Value}").Concat(Rows).ToList();
            return parts.Count > 0 ? string.Join("; ", parts) : Text.Length > 0 ? Text : "no records";
        }
    }

    public class EligibilityField
    {
        public string Name { get; set; } = "";
        public string Value { get; set; } = "";
    }

    public class EligibilitySearchSteps
    {
        private static readonly TimeSpan ResultTimeout = TimeSpan.FromSeconds(60);
        private readonly IWebDriver _driver;

        public EligibilitySearchSteps(IWebDriver driver)
        {
            _driver = driver;
        }

        public MemberEligibilityPage Page => new(_driver);

        public void OpenSearchEligibility(string providerMedicaidId)
        {
            var wait = new WebDriverWait(
                _driver,
                TimeSpan.FromSeconds(30));

            /*
             * Step 1:
             * Open hamburger navigation.
             */
            var hamburger = wait.Until(driver =>
            {
                var element = driver.FindElement(By.Id("menu"));

                return element.Displayed && element.Enabled
                    ? element
                    : null;
            });

            TestContext.WriteLine(
                "Opening hamburger navigation.");

            hamburger.Click();

            /*
             * Step 2:
             * Click Self Service using normal Selenium navigation.
             */
            var selfService = wait.Until(driver =>
            {
                var element = driver.FindElement(
                    By.XPath("//a[normalize-space()='Self Service']"));

                return element.Displayed && element.Enabled
                    ? element
                    : null;
            });

            TestContext.WriteLine(
                "Clicking Self Service.");

            selfService.Click();

            /*
             * Step 3:
             * Open Financial Provider Information.
             */
            var providerPage =
                new FinancialProviderInformationPage(_driver);

            providerPage.WaitUntilElementIsVisible();

            providerPage.TxtMedicaid.Set(providerMedicaidId);

            /*
             * Step 4:
             * Open Prior Authorization.
             */
            TestContext.WriteLine(
                "Clicking Prior Authorization link.");

            providerPage.lnkBtnPriorAuth.Click();

            /*
             * Step 5:
             * Open Member Eligibility Search.
             */
            Page.Open();
        }

        public EligibilitySearchResult Search(EligibilityScenario scenario)
        {
            var page = Page;
            var errorBefore = page.VisibleText(page.ErrorMessage);

            page.Type(page.MedicaidBillingNumber, scenario.MedicaidBillingNumber);
            page.Type(page.Ssn, scenario.Ssn);
            page.Type(page.DateOfBirth, Format(scenario.DateOfBirth));
            page.Type(page.FromDateOfService, Format(scenario.FromDateOfService));
            if (_driver.FindElements(page.ToDateOfService).Any(e => e.Displayed))
                page.Type(page.ToDateOfService, Format(scenario.ToDateOfService));

            string Validation()
            {
                var text = page.FieldValidationText();
                return text.Length > 0 ? text : page.IsDisplayed(page.ValidationMessage) ? Flatten(page.VisibleText(page.ValidationMessage)) : "";
            }

            string? alertText = AcceptAlert();
            if (alertText == null && !page.IsSearchEnabled())
                return new EligibilitySearchResult { Outcome = EligibilityOutcome.Validation, Message = "Search button is disabled - the form rejected the input." };

            var who = scenario.MedicaidBillingNumber;
            bool Found() => !string.IsNullOrWhiteSpace(who)
                            && page.ResultSections()
                                .FirstOrDefault(s => s.Title.Contains("RECIPIENT", StringComparison.OrdinalIgnoreCase))?
                                .Value("Medicaid Billing") == who;

            if (alertText == null)
            {
                try
                {
                    page.Click(page.SearchButton);
                }
                catch (UnhandledAlertException)
                {
                    alertText = AcceptAlert();
                }
            }

            try
            {
                page.Wait(ResultTimeout).Until(_ =>
                {
                    alertText ??= AcceptAlert();
                    return alertText != null
                        || Found()
                        || (page.IsDisplayed(page.ErrorMessage) && page.VisibleText(page.ErrorMessage) != errorBefore)
                        || Validation().Length > 0;
                });
            }
            catch (WebDriverTimeoutException)
            {
                return new EligibilitySearchResult { Outcome = EligibilityOutcome.Timeout, Message = $"No result, error or validation message within {ResultTimeout.TotalSeconds:0} seconds." };
            }

            if (alertText != null)
                return new EligibilitySearchResult { Outcome = EligibilityOutcome.Validation, Message = alertText };

            var error = page.VisibleText(page.ErrorMessage);
            if (!string.IsNullOrEmpty(error) && error != errorBefore)
                return new EligibilitySearchResult { Outcome = EligibilityOutcome.Error, Message = error };

            if (Found())
            {
                return new EligibilitySearchResult
                {
                    Outcome = EligibilityOutcome.Found,
                    Sections = page.ResultSections(),
                };
            }

            return new EligibilitySearchResult { Outcome = EligibilityOutcome.Validation, Message = Validation() };
        }

        public IReadOnlyList<EligibilitySection> ExpandAllSections(Action<EligibilitySection>? afterExpand = null)
        {
            var page = Page;
            var count = page.ResultSections().Count;
            for (var i = 0; i < count; i++)
            {
                page.ExpandSection(i);
                var section = page.ResultSections().ElementAtOrDefault(i);
                if (section != null)
                    afterExpand?.Invoke(section);
            }
            return page.ResultSections();
        }

        public static string Format(DateTime? value) =>
            value?.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture) ?? "";

        private string? AcceptAlert()
        {
            try
            {
                var alert = _driver.SwitchTo().Alert();
                var text = alert.Text;
                alert.Accept();
                return string.IsNullOrWhiteSpace(text) ? "(browser alert)" : text.Trim();
            }
            catch (NoAlertPresentException)
            {
                return null;
            }
        }

        private static string Flatten(string? text) =>
            string.Join(" ", (text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()));
    }
}

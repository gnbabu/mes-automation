using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;
using SeleniumHelper = Selenium.BaseComponents.Utilities.PageHelper;

namespace TC.MemberEligibilitySearch.Pages
{
    public class MemberEligibilityPage
    {
        private readonly IWebDriver _driver;

        public MemberEligibilityPage(IWebDriver driver)
        {
            _driver = driver;
        }

        public By SearchEligibilityIcon => By.XPath("//img[@alt='Search Eligibility']");
        public By MedicaidBillingNumber => By.Id("txtMBN");
        public By Ssn => By.Id("txtSSN");
        public By DateOfBirth => By.Id("txtDOB");
        public By FromDateOfService => By.Id("txtFDOS");
        public By ToDateOfService => By.XPath("//input[@id='txtTDOS' or contains(@id,'TDOS') or contains(@id,'ToDOS') or contains(@id,'ToDos')]");
        public By SearchButton => By.Id("btnSearch");
        public By RecipientInformationHeader => By.XPath("//h1[normalize-space()='RECIPIENT INFORMATION']");
        public By BenefitPlansHeader => By.XPath("//h1[normalize-space()='BENEFIT/ASSIGNMENT PLAN(S)']");
        public By ErrorMessage => By.XPath("//span[contains(normalize-space(),'Error Code') or contains(normalize-space(),'Error Description')]");
        public By ValidationMessage => By.XPath(
            "//span[(contains(@id,'Validator') or contains(@id,'rfv') or contains(@id,'rev') or contains(@id,'cv') or contains(@class,'validation') or contains(translate(@style,'RED','red'),'color:red') or contains(translate(@style,'RED','red'),'color: red'))][string-length(normalize-space())>1][not(contains(normalize-space(),'asterisk'))]" +
            " | //div[contains(@id,'ValidationSummary') or contains(@class,'validation-summary')][normalize-space()!='']" +
            " | //*[self::span or self::label or self::div or self::font or self::p][not(*)][contains(normalize-space(),'Please ') or contains(normalize-space(),'Invalid') or contains(normalize-space(),'invalid') or contains(normalize-space(),'must be') or contains(normalize-space(),'cannot') or contains(normalize-space(),'should be')]");

        public string FieldValidationText()
        {
            try
            {
                var text = ((IJavaScriptExecutor)_driver).ExecuteScript(
                    "return Array.from(document.querySelectorAll(\"[id^='spantxt'], [id*='spantxt']\"))" +
                    ".map(s => (s.textContent || '').replace(/\\s+/g, ' ').trim()).filter(t => t.length > 1)" +
                    ".filter((t, i, all) => all.indexOf(t) === i).join(' ');") as string;
                return text?.Trim() ?? "";
            }
            catch (WebDriverException)
            {
                return "";
            }
        }

        public bool IsSearchEnabled()
        {
            var button = _driver.FindElements(SearchButton).FirstOrDefault(e => e.Displayed);
            return button != null && button.Enabled && string.IsNullOrEmpty(button.GetAttribute("disabled"));
        }

        private const string ReadSectionsScript = @"
const clean = t => (t || '').replace(/\s+/g, ' ').trim();
return JSON.stringify(Array.from(document.querySelectorAll('div.claimTitle')).map((head, index) => {
  const title = clean((head.querySelector('h1') || head).textContent).replace(/[\s+\-]+$/, '');
  const content = head.nextElementSibling || (head.parentElement && head.parentElement.nextElementSibling);
  const fields = [], rows = [];
  if (content) {
    content.querySelectorAll('input:not([type=hidden]):not([type=button]):not([type=submit]), select, textarea').forEach(input => {
      let name = '';
      if (input.id) { const l = content.querySelector('label[for=""' + input.id + '""]'); if (l) name = clean(l.textContent); }
      for (let p = input.parentElement, depth = 0; !name && p && p !== content && depth < 3; p = p.parentElement, depth++) {
        const l = Array.from(p.querySelectorAll('label, span, strong, b')).find(e => !e.contains(input) && clean(e.textContent).length > 0);
        if (l) name = clean(l.textContent);
      }
      const value = input.tagName === 'SELECT' ? clean(input.options[input.selectedIndex] && input.options[input.selectedIndex].text) : clean(input.value);
      fields.push({ name: (name || input.id || 'field').replace(/:$/, ''), value });
    });
    content.querySelectorAll('tr').forEach(tr => {
      const cells = Array.from(tr.querySelectorAll('td')).map(td => clean(td.textContent)).filter(t => t.length > 0);
      if (cells.length) rows.push(cells.join(' | '));
    });
  }
  return { index, title, expanded: head.classList.contains('active'), fields, rows, text: content ? clean(content.textContent).substring(0, 400) : '' };
}));";

        public IReadOnlyList<EligibilitySection> ResultSections()
        {
            try
            {
                var json = ((IJavaScriptExecutor)_driver).ExecuteScript(ReadSectionsScript) as string;
                return string.IsNullOrEmpty(json)
                    ? Array.Empty<EligibilitySection>()
                    : System.Text.Json.JsonSerializer.Deserialize<List<EligibilitySection>>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<EligibilitySection>();
            }
            catch (WebDriverException)
            {
                return Array.Empty<EligibilitySection>();
            }
        }

        public void ExpandSection(int index)
        {
            var head = _driver.FindElements(By.CssSelector("div.claimTitle")).ElementAtOrDefault(index);
            if (head == null || (head.GetAttribute("class") ?? "").Split(' ').Contains("active"))
                return;
            ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].scrollIntoView({block:'center'}); arguments[0].click();", head);
            Thread.Sleep(500);
        }

        public void Open()
        {
            Click(SearchEligibilityIcon);
            SeleniumHelper.WaitUntilElementIsVisibleAndReturn(_driver, MedicaidBillingNumber, TimeoutConfiguration.Element);
        }

        public void Click(By by)
        {
            SeleniumHelper.WaitUntilElementIsVisibleAndReturn(_driver, by, TimeoutConfiguration.Element);
            _driver.CreateSmartElement(by).Click();
            SeleniumHelper.WaitForPostback(_driver, TimeSpan.FromSeconds(30));
        }

        public void Type(By by, string? value)
        {
            SeleniumHelper.WaitUntilElementIsVisibleAndReturn(_driver, by, TimeoutConfiguration.Element);
            var element = _driver.CreateSmartElement(by);
            element.Set(value ?? "");
            element.SendKeys(Keys.Tab);
            SeleniumHelper.WaitForPostback(_driver, TimeSpan.FromSeconds(30));
        }

        public bool IsDisplayed(By by)
        {
            try
            {
                return _driver.FindElements(by).Any(e => e.Displayed);
            }
            catch (StaleElementReferenceException)
            {
                return false;
            }
        }

        public string? VisibleText(By by)
        {
            try
            {
                return _driver.FindElements(by).FirstOrDefault(e => e.Displayed)?.Text?.Trim();
            }
            catch (StaleElementReferenceException)
            {
                return null;
            }
        }

        public string? SectionText(By header)
        {
            try
            {
                var heading = _driver.FindElements(header).FirstOrDefault(e => e.Displayed);
                var container = heading?.FindElements(By.XPath("./ancestor::div[.//*[self::table or self::input or self::span]][1]")).FirstOrDefault();
                return container?.Text?.Trim();
            }
            catch (StaleElementReferenceException)
            {
                return null;
            }
        }

        public WebDriverWait Wait(TimeSpan timeout)
        {
            var wait = new WebDriverWait(_driver, timeout);
            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException), typeof(NoSuchElementException));
            return wait;
        }
    }
}

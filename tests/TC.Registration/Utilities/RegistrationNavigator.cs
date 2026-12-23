using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Configurations;

namespace TC.ProviderDataEntry.Utilities
{
    // The registration pages are ASP.NET WebForms: every Next/Save/AutoPostBack re-renders the
    // page, so any IWebElement found before a postback is stale afterwards. Everything here finds
    // the element again right before using it, retries when it goes stale, and waits for the
    // postback a click started to finish before returning.
    public sealed class RegistrationNavigator
    {
        public const string OptionalSectionMessage = "This is not a required section. To skip this section click on Next button.";

        public static readonly By SectionTitle = By.Id("ctl00_MainContent_ucRegistrationNavigation_lblTitle");
        public static readonly By ScreeningTitle = By.Id("ctl00_MainContent_ucRegistrationNavigation_lblTitlePS");
        public static readonly By RequiredMessage = By.Id("ctl00_MainContent_ucRegistrationNavigation_lblRequired");
        public static readonly By NextButton = By.Id("ctl00_MainContent_ucRegistrationNavigation_btnSaveNext");
        public static readonly By NewProviderTaxonomy = By.Id("ctl00_MainContent_ddlTaxonomyNPPES");

        // "Specialties Confirm" modal shown after Approve on the Specialties review step. Its Confirm
        // button is disabled until the "Specialties Confirmed" checkbox is ticked.
        public static readonly By SpecialtiesConfirmPopup = By.Id("ctl00_MainContent_ucRegistrationNavigation_pnlspecialityConfirmMP");
        public static readonly By SpecialtiesConfirmedCheckbox = By.Id("ctl00_MainContent_ucRegistrationNavigation_chkSpecialityMP");
        public static readonly By SpecialtiesConfirmButton = By.Id("ctl00_MainContent_ucRegistrationNavigation_btnSpecialityConfirmMP");

        private const int MaxStaleAttempts = 3;
        private const int MaxInterceptedClicks = 3;

        private readonly IWebDriver _driver;
        private readonly TimeSpan _timeout;

        public RegistrationNavigator(IWebDriver driver, TimeSpan? timeout = null)
        {
            _driver = driver;
            _timeout = timeout ?? TimeoutConfiguration.Element;
        }

        public string? Title => Text(SectionTitle);

        public bool IsOnSection(string title) => Title == title;

        public bool HasRequiredMessage => Text(RequiredMessage) != null;

        public bool IsOptionalSection => Text(RequiredMessage) == OptionalSectionMessage;

        // ASP.NET AutoPostBack controls start their postback from setTimeout(..., 0), so give it a
        // moment to begin before asking whether one is still in flight.
        public void Settle()
        {
            Thread.Sleep(250);
            PageHelper.WaitForPostback(_driver, _timeout);
        }

        public string? Text(By locator)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return _driver.FindElements(locator).FirstOrDefault()?.Text;
                }
                catch (StaleElementReferenceException) when (attempt < MaxStaleAttempts)
                {
                    Settle();
                }
            }
        }

        public bool IsPresent(By locator) => _driver.FindElements(locator).Count > 0;

        public bool IsDisplayed(By locator)
        {
            try
            {
                return _driver.FindElements(locator).Any(e => e.Displayed);
            }
            catch (StaleElementReferenceException)
            {
                return false;
            }
        }

        public void Click(By locator) => Click(() => _driver.FindElement(locator));

        public void Click(Func<IWebElement> find)
        {
            PageHelper.WaitForPostback(_driver, _timeout);
            var intercepted = 0;
            Until(() => TryClick(find, ref intercepted), () => $"Element was not clickable within {_timeout.TotalSeconds}s. URL: {_driver.Url}");
            Settle();
        }

        // Clicks a button that moves the page on (Next, Approve) and waits until the given label
        // shows different text. Never clicks again once the label has changed, so a slow postback
        // can't make it skip a section.
        // Saving a section is a full-page postback that can take well over a minute in E2E (the old
        // page, title included, stays on screen until the server answers), so allow longer than the
        // per-element timeout. Only accept the new section once the page has finished loading;
        // mid-load the title reads '' and the rest of the page isn't there yet.
        // handlePopups runs on every poll after the click; return true from it when it dealt with a
        // popup (e.g. ConfirmSpecialtiesIfPrompted) so the wait keeps going for the page to move on.
        public void ClickAndWaitForTextChange(Func<IWebElement> find, By textLocator, string description, Func<bool>? handlePopups = null)
        {
            PageHelper.WaitForPostback(_driver, _timeout);
            var before = Text(textLocator);
            var clicked = false;
            var intercepted = 0;

            Until(
                () =>
                {
                    if (clicked && !IsBusy() && Text(textLocator) != before)
                        return true;
                    if (!clicked)
                        clicked = TryClick(find, ref intercepted);
                    else if (!IsBusy())
                        handlePopups?.Invoke();
                    return false;
                },
                () => $"Clicking {description} on '{before}' did not move the page on within {TransitionTimeout.TotalSeconds}s; " +
                      $"it now shows '{Text(textLocator)}'.{PageMessages()} URL: {_driver.Url}{SaveFailureScreenshot(description)}",
                TransitionTimeout);

            Settle();
        }

        public static readonly TimeSpan TransitionTimeout = TimeSpan.FromMinutes(3);

        private bool IsBusy()
        {
            try
            {
                var busy = ((IJavaScriptExecutor)_driver).ExecuteScript(
                    "if (document.readyState !== 'complete') return true;" +
                    "try { return !!(window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager && " +
                    "Sys.WebForms.PageRequestManager.getInstance().get_isInAsyncPostBack()); } catch (e) { return false; }");
                return busy is not bool b || b;
            }
            catch (UnhandledAlertException)
            {
                throw;
            }
            catch (WebDriverException)
            {
                // The script can fail while the browser is swapping documents; that is "busy".
                return true;
            }
        }

        // Validation/error text the page is showing, so a rejected Next says why.
        private string PageMessages()
        {
            try
            {
                var texts = _driver.FindElements(By.XPath(
                        "//*[(contains(@class,'error') or contains(@class,'validation') or contains(@class,'alert') " +
                        "or contains(@id,'ValidationSummary') or contains(@id,'lblError') or contains(@id,'lblMessage')) and normalize-space()]"))
                    .Where(e => e.Displayed)
                    .Select(e => e.Text.Trim())
                    .Where(t => t.Length > 0)
                    .Distinct()
                    .Take(5)
                    .ToList();
                return texts.Count > 0 ? $" Page messages: {string.Join(" | ", texts)}." : "";
            }
            catch (WebDriverException)
            {
                return "";
            }
        }

        private string SaveFailureScreenshot(string description)
        {
            try
            {
                var folder = Path.Combine(Path.GetTempPath(), "RegistrationFailures");
                Directory.CreateDirectory(folder);
                var file = Path.Combine(folder, $"{DateTime.Now:yyyyMMdd_HHmmss}_{string.Concat(description.Where(char.IsLetterOrDigit))}.png");
                ((ITakesScreenshot)_driver).GetScreenshot().SaveAsFile(file);
                return $" Screenshot: {file}";
            }
            catch (WebDriverException)
            {
                return "";
            }
        }

        public void Next() => ClickAndWaitForTextChange(() => _driver.FindElement(NextButton), SectionTitle, "Next");

        // If the "Specialties Confirm" popup is showing: tick "Specialties Confirmed" (that enables
        // Confirm, possibly via a postback), wait until Confirm is enabled, then click it.
        // Returns false when the popup isn't showing, so it's safe to call on any page.
        public bool ConfirmSpecialtiesIfPrompted()
        {
            if (!IsDisplayed(SpecialtiesConfirmPopup))
                return false;

            Until(
                () =>
                {
                    var checkbox = _driver.FindElement(SpecialtiesConfirmedCheckbox);
                    if (!checkbox.Selected)
                        checkbox.Click();
                    return true;
                },
                () => "Could not tick 'Specialties Confirmed' in the Specialties Confirm popup.");

            Settle();

            Until(
                () =>
                {
                    var confirm = _driver.FindElement(SpecialtiesConfirmButton);
                    if (!confirm.Displayed || !confirm.Enabled || confirm.GetAttribute("disabled") != null)
                    {
                        // A postback can redraw the popup with the box unticked again.
                        var checkbox = _driver.FindElement(SpecialtiesConfirmedCheckbox);
                        if (!checkbox.Selected)
                            checkbox.Click();
                        return false;
                    }
                    confirm.Click();
                    return true;
                },
                () => "The Confirm button in the Specialties Confirm popup never became enabled.");

            Settle();
            return true;
        }

        public void SetText(By locator, string text) => SetText(() => _driver.FindElement(locator), text);

        public void SetText(Func<IWebElement> find, string text)
        {
            PageHelper.WaitForPostback(_driver, _timeout);
            Until(
                () =>
                {
                    var element = find();
                    if (!element.Displayed || !element.Enabled)
                        return false;
                    element.Clear();
                    element.SendKeys(text);
                    return true;
                },
                () => $"Could not type into the element within {_timeout.TotalSeconds}s. URL: {_driver.Url}");
            Settle();
        }

        // Re-runs an action that finds its own elements when the page re-renders underneath it.
        public void Retry(Action action)
        {
            for (var attempt = 1; ; attempt++)
            {
                PageHelper.WaitForPostback(_driver, _timeout);
                try
                {
                    action();
                    break;
                }
                catch (StaleElementReferenceException) when (attempt < MaxStaleAttempts)
                {
                    Settle();
                }
            }
            Settle();
        }

        public void WaitUntil(Func<bool> condition, Func<string> describeFailure) => Until(condition, describeFailure);

        // Waits for an element that a successful action makes appear; if it never does, fails with
        // the page's own error/validation text and a screenshot instead of a bare timeout.
        public void WaitUntilDisplayedOrExplain(By locator, string expectation, TimeSpan? timeout = null)
        {
            if (!TryWaitDisplayed(locator, timeout ?? _timeout))
            {
                throw new WebDriverTimeoutException(
                    $"{expectation} did not happen within {(timeout ?? _timeout).TotalSeconds}s.{PageMessages()} URL: {_driver.Url}{SaveFailureScreenshot(expectation)}");
            }
        }

        // Waits up to `timeout` for the element to be displayed; returns false instead of throwing,
        // for steps that only exist in some states of the application.
        public bool TryWaitDisplayed(By locator, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (true)
            {
                if (IsDisplayed(locator))
                    return true;
                if (DateTime.UtcNow >= deadline)
                    return false;
                Thread.Sleep(500);
            }
        }

        // The final Save on the New Provider page redirects to the registration page, whose URL
        // carries the new RegID. Reading the URL before that redirect finishes gives a wrong RegID.
        public string WaitForRegistrationPage()
        {
            var regId = "";
            Until(
                () =>
                {
                    regId = _driver.Url.Split('?').Last().Split('=').Last();
                    return regId.Length > 0 && regId.All(char.IsDigit) && !IsPresent(NewProviderTaxonomy);
                },
                () => $"The registration page did not open within {_timeout.TotalSeconds}s. URL: {_driver.Url}");
            Settle();
            return regId;
        }

        private bool TryClick(Func<IWebElement> find, ref int intercepted)
        {
            var element = find();
            if (!element.Displayed || !element.Enabled)
                return false;

            try
            {
                element.Click();
            }
            catch (ElementClickInterceptedException) when (++intercepted < MaxInterceptedClicks)
            {
                return false;
            }
            catch (ElementClickInterceptedException)
            {
                ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", element);
            }
            return true;
        }

        private void Until(Func<bool> condition, Func<string> describeFailure, TimeSpan? timeout = null)
        {
            var wait = new WebDriverWait(_driver, timeout ?? _timeout) { PollingInterval = TimeSpan.FromMilliseconds(250) };
            wait.IgnoreExceptionTypes(
                typeof(StaleElementReferenceException),
                typeof(NoSuchElementException),
                typeof(ElementNotInteractableException));

            try
            {
                wait.Until(_ => condition());
            }
            catch (WebDriverTimeoutException ex)
            {
                throw new WebDriverTimeoutException(describeFailure(), ex);
            }
        }
    }
}

using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Selenium.BaseComponents.Services;

namespace TC.PNMOperationsReport.Tests.HealthCheck
{
    // Pure reachability smoke tests for the Medicaid/PNM environment - none of these 3 pages
    // need a PNM login (two are public medicaid.ohio.gov pages, the third is the PNM login
    // page itself, checked unauthenticated), so this doesn't use BaseFeatureFixture/
    // LoginByAlias at all - it manages its own browser directly via WebDriverService,
    // matching the pattern already used by TC.OhidEligibilityDemo for login-free checks.
    [TestFixture]
    [NonParallelizable]
    public class HealthCheckTests
    {
        private const string MedicaidHomeUrl = "https://medicaid.ohio.gov/";
        private const string MedicaidProvidersUrl = "https://medicaid.ohio.gov/resources-for-providers/nextgeneration-pnm/nextgeneration-pnm";
        private const string PnmLoginUrl = "https://ohpnm-e2e.omes.maximus.com/OH_PNM_E2E/Account/Login.aspx";

        private static readonly TimeSpan PageTimeout = TimeSpan.FromSeconds(30);

        private readonly WebDriverService _webDriverService = new();
#pragma warning disable NUnit1032 // disposed via _webDriverService.DisposeWebDriver(), not a bare IDisposable
        private IWebDriver _driver = null!;
#pragma warning restore NUnit1032

        [SetUp]
        public void CreateBrowser()
        {
            _driver = _webDriverService.CreateChromeDriver();
        }

        [TearDown]
        public void CloseBrowser()
        {
            if (_driver != null)
                _webDriverService.DisposeWebDriver(_driver);
        }

        [Test, Category("IntegrationTests"), CancelAfter(120000)]
        [Property("Description", "Medicaid Home page is reachable and loads")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_HEALTH_01")]
        public void MedicaidHome_IsReachable() => AssertPageLoads(MedicaidHomeUrl, "Medicaid Home");

        [Test, Category("IntegrationTests"), CancelAfter(120000)]
        [Property("Description", "Medicaid Providers (NextGen PNM) page is reachable and loads")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_HEALTH_02")]
        public void MedicaidProviders_IsReachable() => AssertPageLoads(MedicaidProvidersUrl, "Medicaid Providers");

        [Test, Category("IntegrationTests"), CancelAfter(120000)]
        [Property("Description", "PNM Login page is reachable and shows the login form")]
        [Property("Priority", "High"), Property("TestCaseId", "TC_HEALTH_03")]
        public void PnmLogin_IsReachable()
        {
            AssertPageLoads(PnmLoginUrl, "PNM Login");

            var usernameField = By.Id("ctl00_MainContent_Login1_UserName");
            Wait().Until(d => d.FindElements(usernameField).Any(e => e.Displayed));
            Assert.That(_driver.FindElements(usernameField).Any(e => e.Displayed), Is.True,
                "PNM Login page loaded, but the User ID field wasn't shown.");
        }

        private void AssertPageLoads(string url, string pageName)
        {
            _driver.Navigate().GoToUrl(url);

            Wait().Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState;")!.Equals("complete"));

            Assert.That(_driver.Url, Does.StartWith("https://").Or.StartWith("http://"),
                $"{pageName} ({url}): expected to land on a real page, but the URL is '{_driver.Url}'.");
            Assert.That(_driver.Title, Is.Not.Null.And.Not.Empty,
                $"{pageName} ({url}): page has no title - it may not have loaded.");

            TestContext.Progress.WriteLine($"[{DateTime.Now:HH:mm:ss}] {pageName}: loaded '{_driver.Title}' at {_driver.Url}");
        }

        private WebDriverWait Wait() => new(_driver, PageTimeout) { PollingInterval = TimeSpan.FromMilliseconds(500) };
    }
}

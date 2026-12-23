using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using Selenium.BaseComponents.CommonPages;
using Selenium.BaseComponents.CommonPages.Login;
using Selenium.BaseComponents.Configuration;
using Selenium.BaseComponents.Data;
using Selenium.BaseComponents.Ohid;

//using OpenQA.Selenium.DevTools.V117.Page;
using Selenium.BaseComponents.Services;
using Selenium.BaseComponents.Utilities;
using SeleniumExtensions.Extensions;


namespace Selenium.BaseComponents.Pages
{
    //[Parallelizable]
    public abstract class BaseFeatureFixture : ILoginPage
    {


        public IWebDriver TestWebDriver;
        private string Username;
        private string pswd;
        private string environment = Users.CurrentEnvironment;

        private readonly Dictionary<int, BrowserVideoRecorder> _videoRecorders = new();

        private readonly Dictionary<int, string> _videoPaths = new();

        private bool _usesLoginAliases;

        protected BrowserSessionManager BrowserSessionManager = null!;

        // Set once resolved via the API in OneTimeSetUp; Url below prefers this over
        // LoginService's hard-coded GetLoginUrl() switch when present.
        private string? _resolvedLoginUrl;

        // Service provider for dependency injection
        protected IServiceProvider ServiceProvider;

        // Service layer instances for better separation of concerns
        protected WebDriverService WebDriverService;
        protected LoginService LoginService;
        protected APIGatway APIGateway;

        // Page object for login page
        protected LoginPage LoginPage;

        // Populated automatically from TestParameters (threaded through by TestQueueWorker/
        // NUnitEngineTestRunner, same mechanism as Browser/AccessToken) so any subclass can
        // use them for step-level log/screenshot uploads (e.g. TC.PriorAuthSearch's
        // SaveTestCaseLog/SaveMethodScreenShots calls) without needing its own wiring -
        // moved up here from SearchPATest, which used to declare these locally with nothing
        // ever populating them (always defaulted to 0). Stay 0 when running outside the
        // queue pipeline (e.g. locally via Test Explorer) - same graceful degradation
        // AccessToken already has.
        public int ExecutionId { get; set; }
        public int TestCaseAssignmentId { get; set; }
        public int? ExecutionTestCaseId { get; set; }
        public Guid? WorkflowLeaseToken { get; set; }

        //  public TestContext TestContext { get; set; }

        public string Url
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(_resolvedLoginUrl))
                {
                    return _resolvedLoginUrl;
                }

                throw new InvalidOperationException(
                    "EnvironmentUrl is not configured for this execution.");
            }
        }

        private async Task StartVideoRecordingAsync(
            int loginUserId,
            IWebDriver driver)
        {
            var settings = new SettingsReader();

            if (!bool.TryParse(
                settings.GetSetting("VideoRecording:Enabled"),
                out var enabled) || !enabled)
            {
                return;
            }

            var outputDirectory = Path.Combine(
                Path.GetTempPath(),
                "AutomationVideos",
                ExecutionId.ToString());

            Directory.CreateDirectory(outputDirectory);

            var outputPath = Path.Combine(
                outputDirectory,
                $"{loginUserId}.mp4");

            var recorder = new BrowserVideoRecorder();

            try
            {
                await recorder.StartAsync(driver, outputPath);

                _videoRecorders[loginUserId] = recorder;
                _videoPaths[loginUserId] = outputPath;

                TestContext.WriteLine(
                    $"Video recording initialized: {outputPath}");
            }
            catch (Exception ex)
            {
                TestContext.WriteLine(
                    $"Video recording initialization failed: {ex}");

                try
                {
                    await recorder.DisposeAsync();
                }
                catch (Exception cleanupEx)
                {
                    TestContext.WriteLine(
                        $"Video recorder cleanup failed: {cleanupEx}");
                }
            }
        }

        private async Task StopVideoRecordingsAsync()
        {
            var loginUserIds = _videoRecorders.Keys.ToList();

            foreach (var loginUserId in loginUserIds)
            {
                await StopVideoRecordingAsync(loginUserId);
            }
        }

        protected BaseFeatureFixture()
        {
            InitializeServices();
        }

        private void InitializeServices()
        {
            ServiceProvider = ServiceConfig.CreateServiceProvider();

            WebDriverService =
                ServiceProvider.GetRequiredService<WebDriverService>();

            APIGateway =
                ServiceProvider.GetRequiredService<APIGatway>();

            // One session manager per fixture.
            BrowserSessionManager = new BrowserSessionManager();
        }


        [SetUp]
        public void BeforeEachTest()
        {

        }

        [OneTimeSetUp]
        public virtual async Task InitializeTestSuite()
        {
            if (int.TryParse(
                TestContext.Parameters["ExecutionId"],
                out var executionId))
            {
                ExecutionId = executionId;
            }

            if (int.TryParse(
                TestContext.Parameters["TestCaseAssignmentId"],
                out var assignmentId))
            {
                TestCaseAssignmentId = assignmentId;
            }

            if (int.TryParse(
                TestContext.Parameters["ExecutionTestCaseId"],
                out var executionTestCaseId))
            {
                ExecutionTestCaseId = executionTestCaseId;
            }

            if (Guid.TryParse(
                TestContext.Parameters["WorkflowLeaseToken"],
                out var workflowLeaseToken))
            {
                WorkflowLeaseToken = workflowLeaseToken;
            }

            var environmentDetails =
                await APIGateway.GetEnvironmentDetails();

            if (environmentDetails == null ||
                string.IsNullOrWhiteSpace(environmentDetails.EnvironmentUrl))
            {
                throw new InvalidOperationException(
                    "Unable to resolve EnvironmentUrl for test execution.");
            }

            _resolvedLoginUrl = environmentDetails.EnvironmentUrl;

            /*
             * LoginByAlias() creates and authenticates
             * the browser when the test selects an alias.
             */
        }

        [TearDown]
        public void LogFailureAfterEachTest()
        {
            // Catches a failure inside a [Test] method itself. Runs independently of
            // (and in addition to) any subclass's own [TearDown] (e.g. SearchPATest.
            // AfterTest() for success-path screenshots) - NUnit runs every [TearDown]
            // found across the inheritance chain.
            LogFailureIfAny("Test Execution");
        }

        [OneTimeTearDown]
        public async Task TearDownTestSuite()
        {
            try
            {
                /*
                 * Capture only fixture setup failures.
                 * Test-method failures are already handled
                 * by LogFailureAfterEachTest().
                 */
                if (TestContext.CurrentContext.Result.Outcome.Status ==
                    TestStatus.Failed &&
                    TestContext.CurrentContext.Result.Message?
                        .Contains(
                            "OneTimeSetUp",
                            StringComparison.OrdinalIgnoreCase) == true)
                {
                    LogFailureIfAny("OneTimeSetUp");
                }
            }
            finally
            {
                try
                {
                    /*
                     * Finalize videos while browsers are alive.
                     */
                    await StopVideoRecordingsAsync();
                }
                finally
                {
                    try
                    {
                        BrowserSessionManager?.Dispose();
                    }
                    finally
                    {
                        TestWebDriver = null!;
                        LoginService = null!;
                        LoginPage = null!;

                        if (ServiceProvider is IDisposable disposable)
                        {
                            disposable.Dispose();
                        }
                    }
                }
            }
        }

        private async Task StopVideoRecordingAsync(int loginUserId)
        {
            if (!_videoRecorders.TryGetValue(
                loginUserId,
                out var recorder))
            {
                return;
            }

            try
            {
                var videoPath = await recorder.StopAsync();

                if (string.IsNullOrWhiteSpace(videoPath) ||
                    !File.Exists(videoPath))
                {
                    TestContext.WriteLine(
                        $"Video file unavailable. LoginUserId={loginUserId}");

                    return;
                }

                TestContext.WriteLine(
                    $"Video finalized. LoginUserId={loginUserId}, " +
                    $"Path={videoPath}");

                /*
                 * Upload finalized MP4.
                 */
                var executionVideoId =
                    await APIGateway.SaveExecutionVideoAsync(
                        ExecutionId,
                        TestCaseAssignmentId,
                        loginUserId,
                        videoPath);

                if (executionVideoId.HasValue)
                {
                    TestContext.WriteLine(
                        $"Video uploaded successfully. " +
                        $"ExecutionVideoId={executionVideoId.Value}");

                    /*
                     * Delete temporary file only after
                     * successful upload.
                     */
                    try
                    {
                        File.Delete(videoPath);
                    }
                    catch (Exception ex)
                    {
                        TestContext.WriteLine(
                            $"Unable to delete temporary video: {ex.Message}");
                    }
                }
                else
                {
                    TestContext.WriteLine(
                        $"Video upload failed. Local file retained: {videoPath}");
                }
            }
            catch (Exception ex)
            {
                TestContext.WriteLine(
                    $"Video processing failed. " +
                    $"LoginUserId={loginUserId}, Error={ex.Message}");
            }
            finally
            {
                try
                {
                    await recorder.DisposeAsync();
                }
                catch (Exception ex)
                {
                    TestContext.WriteLine(
                        $"Video recorder disposal failed. " +
                        $"LoginUserId={loginUserId}, Error={ex.Message}");
                }
                finally
                {
                    _videoRecorders.Remove(loginUserId);
                    _videoPaths.Remove(loginUserId);
                }
            }
        }

        private void LogFailureIfAny(string stepName)
        {
            if ((ExecutionId <= 0 || TestCaseAssignmentId <= 0)
                && !LocalRun.IsActive)
            {
                TestContext.WriteLine(
                    "Execution failure log skipped because " +
                    $"ExecutionId={ExecutionId} and " +
                    $"TestCaseAssignmentId={TestCaseAssignmentId}.");

                return;
            }

            try
            {
                var result = TestContext.CurrentContext.Result;

                if (result.Outcome.Status != TestStatus.Failed)
                    return;

                string? currentUrl = null;
                int? screenshotId = null;

                /*
                 * Capture failure screenshot using the
                 * new ExecutionScreenshot API.
                 */
                if (TestWebDriver != null)
                {
                    try
                    {
                        currentUrl = TestWebDriver.Url;

                        var screenshotBytes = Common.PrintScreenShot(
                            TestWebDriver,
                            $"Failure_{stepName}");

                        if (screenshotBytes != null &&
                            screenshotBytes.Length > 0 &&
                            ExecutionId > 0 &&
                            TestCaseAssignmentId > 0)
                        {
                            screenshotId = APIGateway.SaveExecutionScreenshot(
                                new ExecutionScreenshotUpload
                                {
                                    ExecutionId = ExecutionId,
                                    ExecutionTestCaseId = ExecutionTestCaseId,
                                    TestCaseAssignmentId = TestCaseAssignmentId,
                                    WorkflowLeaseToken = WorkflowLeaseToken,
                                    Caption = $"Failure_{stepName}",
                                    FileName = $"Failure_{Guid.NewGuid():N}.png",
                                    ContentType = "image/png",
                                    FileBytes = screenshotBytes
                                });

                            TestContext.WriteLine(
                                screenshotId.HasValue
                                    ? $"Failure screenshot saved. ScreenshotId={screenshotId}"
                                    : "Failure screenshot upload failed.");
                        }
                    }
                    catch (Exception screenshotException)
                    {
                        TestContext.WriteLine(
                            "Failure screenshot could not be saved: " +
                            screenshotException.Message);
                    }
                }

                /*
                 * Build failure message.
                 */
                var logMessage =
                    result.Message ?? "Test failed with no message.";

                if (!string.IsNullOrWhiteSpace(currentUrl))
                {
                    logMessage +=
                        Environment.NewLine +
                        Environment.NewLine +
                        $"URL at failure: {currentUrl}";
                }

                /*
                 * Save failure execution log.
                 */
                var failureLog = new TestCaseExecutionLog
                {
                    ExecutionId = ExecutionId,
                    ExecutionTestCaseId = ExecutionTestCaseId,
                    TestCaseAssignmentId = TestCaseAssignmentId,
                    WorkflowLeaseToken = WorkflowLeaseToken,
                    StepName = stepName,
                    LogMessage = logMessage,
                    LogLevel = TestCaseLogLevel.Fail,
                    ExecutionStatus = ExecutionStatus.Failed,
                    ErrorStackTrace = result.StackTrace,
                    ScreenshotId = null
                };

                APIGateway.SaveTestCaseLog(failureLog);
            }
            catch (Exception ex)
            {
                /*
                 * Logging must never hide or replace
                 * the original test failure.
                 */
                TestContext.WriteLine(
                    $"LogFailureIfAny failed: {ex.Message}");
            }
        }


        // Used for a mid-test role switch (e.g. TC.Registration logging in as a
        // different role partway through a test) - a genuinely different, unattended
        // use case from the initial OneTimeSetUp login (an explicitly-picked
        // LoginUserId, resolved once up front). Resolves via the API first
        // (Environment + role, see APIGatway.GetLoginUserCredentialsByRole); no more
        // hard-coded UserCredentials fallback - fails clearly instead, since silently
        // logging in with the wrong (or no) credentials for a role switch is worse than
        // a clear error.
        public void LoginByProfile(string profile)
        {
            var credentials = APIGateway.GetLoginUserCredentialsByRole(profile).GetAwaiter().GetResult();
            if (credentials == null || string.IsNullOrWhiteSpace(credentials.UserName))
            {
                throw new InvalidOperationException(
                    $"No login user is configured for role '{profile}' in this environment. " +
                    "Add one via the Environment Management > Login Users screen.");
            }

            // 3-arg overload with this fixture's own resolved Url (API-backed, falls
            // back to LoginService.GetLoginUrl() only if nothing else resolved it) -
            // deliberately not the 2-arg Login(userName, password), which always calls
            // LoginService.GetLoginUrl() directly and has no way to see this fixture's
            // own _resolvedLoginUrl.
            LoginService.Login(Url, credentials.UserName, credentials.Password);
        }

        public bool IsActive()
        {
            return LoginService.IsActive();
        }

        #region Cancel Change Password
        public void ClickCancelButton()
        {
            // Handled by LoginPage
            if (LoginPage != null)
            {
                LoginPage.ClickCancelButton();
            }
        }
        #endregion

        public void Login(
            string loginUrl,
            string userName,
            string password)
        {
            if (LoginService == null)
            {
                throw new InvalidOperationException(
                    "No active browser session. Call LoginByAlias() first.");
            }

            LoginService.Login(
                loginUrl,
                userName,
                password);
        }

        public void Login(string userName, string password)
        {
            LoginService.Login(userName, password);
        }

        public void LoginEmc(string userName, string password)
        {
            //TestWebDriver.Navigate().GoToUrl(Url);

            if (LoginPage != null)
            {
                LoginPage.UserName.Set(userName);
                LoginPage.Password.Set(password);
                LoginPage.LoginButton.Click();
            }
        }

        private void PauseVideoRecording(int loginUserId)
        {
            if (_videoRecorders.TryGetValue(
                loginUserId,
                out var recorder))
            {
                recorder.Pause();
            }
        }

        private void ResumeVideoRecording(int loginUserId)
        {
            if (_videoRecorders.TryGetValue(
                loginUserId,
                out var recorder))
            {
                recorder.Resume();
            }
        }

        public void LogOut()
        {
            LoginService.Logout();
        }
        private static class AuthenticationType
        {
            public const int UserNamePassword = 1;
            public const int OhidTotp = 2;
        }
        private void SetVideoRecording(int loginUserId, bool enabled)
        {
            if (enabled)
                ResumeVideoRecording(loginUserId);
            else
                PauseVideoRecording(loginUserId);
        }

        private void AuthenticateSession(IWebDriver driver, LoginUserCredentials credentials)
        {
            Action<string> captureScreenshot =
                caption => CaptureLoginScreenshot(driver, caption);

            Action<bool> videoRecording =
                enabled => SetVideoRecording(credentials.LoginUserId, enabled);

            switch (credentials.AuthenticationTypeId)
            {
                case AuthenticationType.UserNamePassword:
                    {
                        // Regular username/password authentication.
                        new LoginService(
                                driver,
                                environment,
                                captureScreenshot,
                                videoRecording)
                            .Login(
                                Url,
                                credentials.UserName,
                                credentials.Password);

                        break;
                    }

                case AuthenticationType.OhidTotp:
                    {
                        // OHID IOP authentication with TOTP.
                        if (string.IsNullOrWhiteSpace(credentials.TotpSecret))
                        {
                            throw new InvalidOperationException(
                                "TOTP secret is missing for the OHID IOP account.");
                        }

                        IOtpProvider otpProvider =
                            new TotpOtpProvider(credentials.TotpSecret);

                        new OhidLoginService(
                                driver,
                                (step, message) =>
                                    TestContext.WriteLine($"{step}: {message}"),
                                captureScreenshot,
                                videoRecording)
                            .Login(
                                Url,
                                credentials.UserName,
                                credentials.Password,
                                otpProvider);

                        break;
                    }

                default:
                    throw new InvalidOperationException(
                        $"Unsupported AuthenticationTypeId: " +
                        $"{credentials.AuthenticationTypeId}");
            }
        }
        protected async Task LoginByAlias(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                throw new ArgumentException(
                    "Login alias is required.",
                    nameof(alias));
            }

            /*
             * Step 1:
             * Resolve the account explicitly mapped
             * to this alias.
             */
            var credentials =
                await APIGateway.GetLoginUserCredentialsByAlias(
                    alias);

            /*
             * Step 2:
             * Reuse an existing browser session
             * when LoginUserId matches.
             */
            if (BrowserSessionManager.TryActivate(
                credentials.LoginUserId,
                out var existingDriver))
            {
                ActivateBrowserSession(existingDriver!);
                AuthenticateSession(existingDriver!, credentials);
                return;
            }

            /*
             * Step 3:
             * Create an isolated browser session.
             */
            bool registered = false;
            IWebDriver? newDriver = null;

            try
            {
                newDriver = CreateBrowserDriver();

                await StartVideoRecordingAsync(
                    credentials.LoginUserId,
                    newDriver);

                /*
                 * Step 4:
                 * Authenticate the new session.
                 */
                AuthenticateSession(newDriver, credentials);

                /*
                 * Step 5:
                 * Register the authenticated session.
                 */
                BrowserSessionManager.RegisterAndActivate(
                    credentials.LoginUserId,
                    newDriver);

                registered = true;

                /*
                 * Step 6:
                 * Make this session active.
                 */
                ActivateBrowserSession(newDriver);

                ResumeVideoRecording(credentials.LoginUserId);

                if (credentials.AuthenticationTypeId == AuthenticationType.UserNamePassword)
                {
                    CaptureLoginScreenshot(
                        newDriver,
                        "PNM_LandingPage");
                }
            }
            catch
            {
                if (!registered)
                {
                    /*
                     * Stop recording before disposing
                     * the failed browser session.
                     */
                    await StopVideoRecordingAsync(
                        credentials.LoginUserId);

                    if (newDriver != null)
                    {
                        WebDriverService.DisposeWebDriver(newDriver);
                    }
                }

                throw;
            }
        }

        // Browser for a new session: the Browser test parameter (Portal runs), else localrun.json's
        // Browser (local runs), else Chrome.
        private IWebDriver CreateBrowserDriver()
        {
            var browser =
                TestContext.Parameters["Browser"]
                ?? (LocalRun.IsActive
                    ? LocalRun.Browser
                    : null);

            return string.Equals(
                browser,
                "Edge",
                StringComparison.OrdinalIgnoreCase)
                ? WebDriverService.CreateEdgeDriver()
                : WebDriverService.CreateChromeDriver();
        }

        private void CaptureLoginScreenshot(
            IWebDriver driver,
            string caption)
        {
            if (ExecutionId <= 0 || TestCaseAssignmentId <= 0)
                return;

            try
            {
                var bytes = Common.PrintScreenShot(driver, caption);

                if (bytes == null || bytes.Length == 0)
                    return;

                var screenshotId = APIGateway.SaveExecutionScreenshot(
                    new ExecutionScreenshotUpload
                    {
                        ExecutionId = ExecutionId,
                        ExecutionTestCaseId = ExecutionTestCaseId,
                        TestCaseAssignmentId = TestCaseAssignmentId,
                        WorkflowLeaseToken = WorkflowLeaseToken,
                        Caption = caption,
                        FileName = $"{caption}.png",
                        ContentType = "image/png",
                        FileBytes = bytes
                    });

                TestContext.WriteLine(
                    screenshotId.HasValue
                        ? $"Screenshot saved: {caption}, ScreenshotId={screenshotId}, URL={driver.Url}"
                        : $"Screenshot upload failed: {caption}, URL={driver.Url}");
            }
            catch (Exception ex)
            {
                TestContext.WriteLine(
                    $"Screenshot failed ({caption}): {ex.Message}");
            }
        }

        private void ActivateBrowserSession(IWebDriver driver)
        {
            ArgumentNullException.ThrowIfNull(driver);

            TestWebDriver = driver;

            LoginService = new LoginService(
                driver,
                environment);

            LoginPage = new LoginPage(driver);
        }

    }
}

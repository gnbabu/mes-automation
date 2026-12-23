using Newtonsoft.Json;
using NUnit.Framework;
using System.Data;
using System.Net.Http.Headers;
using System.Text;

namespace Selenium.BaseComponents.Utilities
{
    public class APIGatway
    {
        private SettingsReader _settingReader;
        public APIGatway()
        {
            _settingReader = new SettingsReader();
        }

        // Short-lived JWT minted by AutomationAPI's ServiceTokenGenerator and threaded in
        // via NUnit TestParameters (the same mechanism Browser already uses) - read here
        // so calls to [Authorize]-protected endpoints (e.g. GetAutomationData below) don't
        // 401. Absent when running outside the queue-driven pipeline (e.g. locally via
        // Test Explorer), in which case those calls simply go out unauthenticated, same as
        // before this existed.
        private static string? AccessToken => NUnit.Framework.TestContext.Parameters["AccessToken"];

        private static void AttachAuthIfAvailable(HttpClient httpClient)
        {
            if (!string.IsNullOrWhiteSpace(AccessToken))
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        }

        private static void SaveScreenshotLocally(TestScreenshot screenshot)
        {
            try
            {
                LocalRun.SaveScreenshot(screenshot);
            }
            catch (Exception ex)
            {
                NUnit.Framework.TestContext.WriteLine($"Local screenshot save failed: {ex.Message}");
            }
        }

        public long? SaveTestCaseLog(
            TestCaseExecutionLog testCaseExecutionLog)
        {
            //if (LocalRun.IsActive)
            //{
            //    LocalRun.Log(
            //        testCaseExecutionLog);

            //    return null;
            //}

            try
            {
                if (testCaseExecutionLog.ExecutionId <= 0)
                {
                    TestContext.WriteLine(
                        "SaveTestCaseLog skipped: " +
                        "ExecutionId was not supplied.");

                    return null;
                }

                if (testCaseExecutionLog.TestCaseAssignmentId <= 0)
                {
                    TestContext.WriteLine(
                        "SaveTestCaseLog skipped: " +
                        "TestCaseAssignmentId was not supplied.");

                    return null;
                }

                var apiUrl =
                    _settingReader.GetSetting(
                        "AppSettings:AutomationAPI");

                if (string.IsNullOrWhiteSpace(apiUrl))
                {
                    TestContext.WriteLine(
                        "SaveTestCaseLog failed: " +
                        "AppSettings:AutomationAPI is missing.");

                    return null;
                }

                var message =
                    JsonConvert.SerializeObject(
                        testCaseExecutionLog);

                using var httpClient =
                    new HttpClient();

                AttachAuthIfAvailable(
                    httpClient);

                using var content =
                    new StringContent(
                        message,
                        Encoding.UTF8,
                        "application/json");

                using var requestMessage =
                    new HttpRequestMessage(
                        HttpMethod.Post,
                        $"{apiUrl.TrimEnd('/')}/" +
                        "api/TestCaseExecutionLog")
                    {
                        Content =
                            content
                    };

                using var response =
                    httpClient
                        .SendAsync(
                            requestMessage)
                        .GetAwaiter()
                        .GetResult();

                var responseBody =
                    response.Content
                        .ReadAsStringAsync()
                        .GetAwaiter()
                        .GetResult();

                if (!response.IsSuccessStatusCode)
                {
                    TestContext.WriteLine(
                        $"SaveTestCaseLog failed: " +
                        $"{(int)response.StatusCode} " +
                        $"{response.ReasonPhrase}. " +
                        $"ExecutionId=" +
                        $"{testCaseExecutionLog.ExecutionId}, " +
                        $"TestCaseAssignmentId=" +
                        $"{testCaseExecutionLog.TestCaseAssignmentId}. " +
                        $"Response={responseBody}");

                    return null;
                }

                var result =
                    JsonConvert.DeserializeAnonymousType(
                        responseBody,
                        new
                        {
                            TestCaseExecutionLogId = 0L
                        });

                if (
                    result == null ||
                    result.TestCaseExecutionLogId <= 0
                )
                {
                    TestContext.WriteLine(
                        "SaveTestCaseLog succeeded but the API " +
                        "did not return TestCaseExecutionLogId.");

                    return null;
                }

                return result.TestCaseExecutionLogId;
            }
            catch (Exception ex)
            {
                TestContext.WriteLine(
                    $"SaveTestCaseLog failed: {ex.Message}");

                return null;
            }
        }

        public async Task<int?> SaveExecutionVideoAsync(
    int executionId,
    int testCaseAssignmentId,
    int loginUserId,
    string videoPath)
        {
            if (LocalRun.IsActive)
            {
                TestContext.WriteLine(
                    $"Video retained locally: {videoPath}");

                return null;
            }

            if (executionId <= 0 ||
                testCaseAssignmentId <= 0 ||
                loginUserId <= 0)
            {
                TestContext.WriteLine(
                    "SaveExecutionVideo skipped: Invalid execution identifiers.");

                return null;
            }

            if (string.IsNullOrWhiteSpace(videoPath) ||
                !File.Exists(videoPath))
            {
                TestContext.WriteLine(
                    "SaveExecutionVideo skipped: Video file does not exist.");

                return null;
            }

            try
            {
                var apiUrl = _settingReader.GetSetting(
                    "AppSettings:AutomationAPI");

                if (string.IsNullOrWhiteSpace(apiUrl))
                {
                    TestContext.WriteLine(
                        "SaveExecutionVideo failed: AutomationAPI URL is missing.");

                    return null;
                }

                using var httpClient = new HttpClient
                {
                    BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/"),
                    Timeout = TimeSpan.FromMinutes(10)
                };

                AttachAuthIfAvailable(httpClient);

                using var form = new MultipartFormDataContent();

                form.Add(
                    new StringContent(executionId.ToString()),
                    "ExecutionId");

                form.Add(
                    new StringContent(testCaseAssignmentId.ToString()),
                    "TestCaseAssignmentId");

                form.Add(
                    new StringContent(loginUserId.ToString()),
                    "LoginUserId");

                await using var fileStream = new FileStream(
                    videoPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    81920,
                    useAsync: true);

                using var fileContent = new StreamContent(fileStream);

                fileContent.Headers.ContentType =
                    new MediaTypeHeaderValue("video/mp4");

                form.Add(
                    fileContent,
                    "File",
                    Path.GetFileName(videoPath));

                using var response = await httpClient.PostAsync(
                    "api/ExecutionVideo",
                    form);

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    TestContext.WriteLine(
                        $"SaveExecutionVideo failed: " +
                        $"{(int)response.StatusCode} " +
                        $"{response.ReasonPhrase}. " +
                        $"ExecutionId={executionId}, " +
                        $"LoginUserId={loginUserId}. " +
                        $"Response={responseBody}");

                    return null;
                }

                var result = JsonConvert.DeserializeAnonymousType(
                    responseBody,
                    new
                    {
                        ExecutionVideoId = 0,
                        DocumentId = 0
                    });

                if (result == null ||
                    result.ExecutionVideoId <= 0)
                {
                    TestContext.WriteLine(
                        "SaveExecutionVideo failed: " +
                        "API did not return a valid ExecutionVideoId.");

                    return null;
                }

                TestContext.WriteLine(
                    $"Execution video uploaded successfully. " +
                    $"ExecutionId={executionId}, " +
                    $"LoginUserId={loginUserId}, " +
                    $"ExecutionVideoId={result.ExecutionVideoId}");

                return result.ExecutionVideoId;
            }
            catch (Exception ex)
            {
                TestContext.WriteLine(
                    $"SaveExecutionVideo failed: {ex.Message}");

                return null;
            }
        }


        // Single-screenshot insert (as opposed to SaveMethodScreenShots' bulk insert,
        // used by every test class's own success-path TearDown) - returns the generated
        // ScreenshotId so the caller can link it back to a specific TestCaseExecutionLog
        // row (see BaseFeatureFixture.LogFailureIfAny). Returns null on any
        // failure/absence, matching every other best-effort APIGatway call's pattern of
        // never throwing.
        public int? SaveMethodScreenShot(TestScreenshot screenshot)
        {
            if (LocalRun.IsActive)
            {
                SaveScreenshotLocally(screenshot);
                return null;
            }

            try
            {
                string apiUrl = _settingReader.GetSetting("AppSettings:AutomationAPI");
                string message = JsonConvert.SerializeObject(screenshot);

                using (var httpClient = new HttpClient())
                {
                    AttachAuthIfAvailable(httpClient);

                    StringContent content = new StringContent(message, Encoding.UTF8, "application/json");

                    var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{apiUrl}api/TestScreenshots");

                    requestMessage.Content = content;

                    HttpResponseMessage httpResponseMessage = httpClient.SendAsync(requestMessage).Result;

                    if (!httpResponseMessage.IsSuccessStatusCode)
                    {
                        NUnit.Framework.TestContext.WriteLine(
                            $"SaveMethodScreenShot failed: {(int)httpResponseMessage.StatusCode} {httpResponseMessage.ReasonPhrase}");
                        return null;
                    }

                    string responseBody = httpResponseMessage.Content.ReadAsStringAsync().Result;
                    var parsed = JsonConvert.DeserializeAnonymousType(responseBody, new { ScreenshotId = 0 });
                    return parsed?.ScreenshotId > 0 ? parsed.ScreenshotId : null;
                }
            }
            catch (Exception ex)
            {
                NUnit.Framework.TestContext.WriteLine($"SaveMethodScreenShot failed: {ex.Message}");
                return null;
            }
        }

        public void SaveMethodScreenShots(List<TestScreenshot> screenshots)
        {
            if (LocalRun.IsActive)
            {
                foreach (var screenshot in screenshots)
                    SaveScreenshotLocally(screenshot);
                return;
            }

            try
            {
                string apiUrl = _settingReader.GetSetting("AppSettings:AutomationAPI");
                string message = JsonConvert.SerializeObject(screenshots);

                using (var httpClient = new HttpClient())
                {
                    AttachAuthIfAvailable(httpClient);

                    StringContent content = new StringContent(message, Encoding.UTF8, "application/json");

                    var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{apiUrl}api/TestScreenshots/bulk");

                    requestMessage.Content = content;

                    HttpResponseMessage httpResponseMessage = httpClient.SendAsync(requestMessage).Result;

                    if (!httpResponseMessage.IsSuccessStatusCode)
                    {
                        NUnit.Framework.TestContext.WriteLine(
                            $"SaveMethodScreenShots failed: {(int)httpResponseMessage.StatusCode} {httpResponseMessage.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                NUnit.Framework.TestContext.WriteLine($"SaveMethodScreenShots failed: {ex.Message}");
            }
        }


        // Resolves the Environment's URL/RequiresAuthentication flag - read by
        // BaseFeatureFixture in OneTimeSetUp using EnvironmentId from TestContext.
        // Parameters (threaded through by TestQueueWorker/NUnitEngineTestRunner, same
        // mechanism as Browser/AccessToken). Returns null on any failure/absence (API
        // unreachable, no EnvironmentId supplied - e.g. a local Test Explorer run outside
        // the queue pipeline) so the caller can fall back to today's hard-coded
        // UserCredentials/LoginService behavior, matching SaveTestCaseLog's pattern of
        // never throwing out of a best-effort call.
        public async Task<EnvironmentDetails?> GetEnvironmentDetails()
        {
            if (LocalRun.IsActive)
                return LocalRun.Environment();

            string? environmentId = NUnit.Framework.TestContext.Parameters["EnvironmentId"];
            if (string.IsNullOrWhiteSpace(environmentId))
                return null;

            try
            {
                string apiUrl = _settingReader.GetSetting("AppSettings:AutomationAPI");

                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(apiUrl);
                    httpClient.DefaultRequestHeaders.Accept.Clear();
                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                    AttachAuthIfAvailable(httpClient);

                    HttpResponseMessage response = await httpClient.GetAsync($"api/Environment/{environmentId}");

                    if (!response.IsSuccessStatusCode)
                    {
                        NUnit.Framework.TestContext.WriteLine(
                            $"GetEnvironmentDetails failed: {(int)response.StatusCode} {response.ReasonPhrase}");
                        return null;
                    }

                    string data = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<EnvironmentDetails>(data);
                }
            }
            catch (Exception ex)
            {
                NUnit.Framework.TestContext.WriteLine($"GetEnvironmentDetails failed: {ex.Message}");
                return null;
            }
        }

        // Resolves the specific login user explicitly picked at Run Now/Schedule time
        // (LoginUserId from TestContext.Parameters) - the only call that ever receives a
        // decrypted password, only reachable with the service JWT this process already
        // carries as AccessToken (see LoginUserController.GetCredentials). Returns null
        // on any failure/absence (no LoginUserId supplied - e.g. the environment doesn't
        // require authentication, or a local Test Explorer run) so the caller falls back
        // to today's hard-coded UserCredentials behavior.
        public async Task<LoginUserCredentials?> GetLoginUserCredentials(string? role)
        {
            if (LocalRun.IsActive)
            {
                if (
                    !string.IsNullOrWhiteSpace(
                        role)
                )
                {
                    return LocalRun
                        .LoginUserByRole(
                            role);
                }

                return LocalRun.LoginUser();
            }

            var assignmentTestCaseId =
                NUnit.Framework.TestContext
                    .Parameters[
                        "TestCaseAssignmentId"];

            if (
                string.IsNullOrWhiteSpace(
                    assignmentTestCaseId)
            )
            {
                NUnit.Framework.TestContext.WriteLine(
                    "GetLoginUserCredentials failed: " +
                    "AssignmentTestCaseId was not supplied.");

                return null;
            }

            try
            {
                var apiUrl =
                    _settingReader.GetSetting(
                        "AppSettings:AutomationAPI");

                using var httpClient =
                    new HttpClient
                    {
                        BaseAddress =
                            new Uri(apiUrl)
                    };

                httpClient
                    .DefaultRequestHeaders
                    .Accept
                    .Clear();

                httpClient
                    .DefaultRequestHeaders
                    .Accept
                    .Add(
                        new MediaTypeWithQualityHeaderValue(
                            "application/json"));

                AttachAuthIfAvailable(
                    httpClient);

                var requestUrl =
                    "api/LoginUser/" +
                    "test-case-assignment/" +
                    $"{Uri.EscapeDataString(assignmentTestCaseId)}" +
                    "/credentials";

                /*
                 * When the fixture declares a profile:
                 *
                 * [TestFixture("TechAdmin")]
                 *
                 * resolve the credential assigned to this test-case
                 * assignment whose UserRole is TechAdmin.
                 *
                 * Without a role, the API resolves IsPrimary = 1.
                 */
                if (
                    !string.IsNullOrWhiteSpace(
                        role)
                )
                {
                    requestUrl +=
                        "?role=" +
                        Uri.EscapeDataString(
                            role);
                }

                var response =
                    await httpClient.GetAsync(
                        requestUrl);

                if (!response.IsSuccessStatusCode)
                {
                    var responseBody =
                        await response.Content
                            .ReadAsStringAsync();

                    NUnit.Framework.TestContext.WriteLine(
                        $"GetLoginUserCredentials failed: " +
                        $"{(int)response.StatusCode} " +
                        $"{response.ReasonPhrase}. " +
                        $"TestCaseAssignmentId=" +
                        $"{assignmentTestCaseId}, " +
                        $"Role={role ?? "(Primary)"}. " +
                        $"Response={responseBody}");

                    return null;
                }

                var data =
                    await response.Content
                        .ReadAsStringAsync();

                return JsonConvert
                    .DeserializeObject<
                        LoginUserCredentials>(
                        data);
            }
            catch (Exception ex)
            {
                NUnit.Framework.TestContext.WriteLine(
                    $"GetLoginUserCredentials failed: " +
                    $"{ex.Message}");

                return null;
            }
        }

        // Used only by BaseFeatureFixture.LoginByProfile's mid-test role-switch (e.g.
        // TC.Registration logging in as a different role partway through a test) - a
        // genuinely different, unattended use case from the initial Run Now/Schedule
        // login (which uses GetLoginUserCredentials, keyed by an explicitly-picked
        // LoginUserId, not a role). Role-keyed lookup is appropriate here specifically,
        // since there's no human picking from a dropdown mid-test. Returns null on any
        // failure/absence (no EnvironmentId supplied, no login user configured for that
        // role in that environment, API unreachable, etc.) so the caller can fail
        // clearly rather than silently falling back to removed hard-coded data.
        public async Task<LoginUserCredentials?> GetLoginUserCredentialsByRole(string role)
        {
            if (LocalRun.IsActive)
            {
                return LocalRun
                    .LoginUserByRole(
                        role);
            }

            if (string.IsNullOrWhiteSpace(role))
            {
                return null;
            }

            /*
             * Reuse the assignment-scoped resolution.
             *
             * Initial login:
             *   TestCaseAssignment + TechAdmin
             *
             * Mid-test switch:
             *   TestCaseAssignment + Provider
             */
            return await GetLoginUserCredentials(
                role);
        }

        public async Task<string?> GetTestCaseData(
            int testCaseAssignmentId,
            int executionId = 0,
            string? scenarioPath = null)
        {
            if (LocalRun.IsActive)
            {
                throw new InvalidOperationException(
                    "Local test data must be loaded through " +
                    "LocalRun.TestData(flowName).");
            }

            if (testCaseAssignmentId <= 0)
            {
                TestContext.WriteLine(
                    "GetTestCaseData failed: " +
                    "TestCaseAssignmentId was not supplied.");

                return null;
            }

            try
            {
                var apiUrl = _settingReader.GetSetting(
                    "AppSettings:AutomationAPI");

                if (string.IsNullOrWhiteSpace(apiUrl))
                {
                    TestContext.WriteLine(
                        "GetTestCaseData failed: " +
                        "AppSettings:AutomationAPI is missing.");

                    return null;
                }

                using var httpClient = new HttpClient
                {
                    BaseAddress = new Uri(
                        apiUrl.TrimEnd('/') + "/")
                };

                httpClient.DefaultRequestHeaders
                    .Accept.Clear();

                httpClient.DefaultRequestHeaders
                    .Accept.Add(
                        new MediaTypeWithQualityHeaderValue(
                            "application/json"));

                AttachAuthIfAvailable(httpClient);

                /*
                 * Existing runtime endpoint.
                 */
                var requestUrl =
                    "api/TestDataManagement/runtime" +
                    $"?testCaseAssignmentId={testCaseAssignmentId}";

                /*
                 * Add execution context when available.
                 */
                if (!string.IsNullOrWhiteSpace(scenarioPath))
                {
                    if (executionId <= 0)
                    {
                        throw new InvalidOperationException(
                            "ExecutionId is required when ScenarioPath is supplied.");
                    }

                    requestUrl +=
                        $"&executionId={executionId}" +
                        $"&scenarioPath={Uri.EscapeDataString(scenarioPath.Trim())}";
                }

                /*
                 * Add selected scenario when supplied.
                 */
                if (!string.IsNullOrWhiteSpace(scenarioPath))
                {
                    requestUrl +=
                        "&scenarioPath=" +
                        Uri.EscapeDataString(
                            scenarioPath.Trim());
                }

                using var response =
                    await httpClient.GetAsync(requestUrl);

                var responseBody =
                    await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    TestContext.WriteLine(
                        $"GetTestCaseData failed: " +
                        $"{(int)response.StatusCode} " +
                        $"{response.ReasonPhrase}. " +
                        $"TestCaseAssignmentId=" +
                        $"{testCaseAssignmentId}, " +
                        $"ExecutionId={executionId}, " +
                        $"ScenarioPath={scenarioPath ?? "(None)"}. " +
                        $"Response={responseBody}");

                    return null;
                }

                return responseBody;
            }
            catch (Exception ex)
            {
                TestContext.WriteLine(
                    $"GetTestCaseData failed: {ex.Message}");

                return null;
            }
        }

        public async Task<List<AutomationData>> GetAutomationData(string flowName)
        {
            if (LocalRun.IsActive)
                return LocalRun.AutomationData(flowName);

            List<AutomationData> AutomationData = new List<AutomationData>();
            string apiUrl = _settingReader.GetSetting("AppSettings:AutomationAPI");
            
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(apiUrl);
                    httpClient.DefaultRequestHeaders.Accept.Clear();
                    httpClient.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
                    AttachAuthIfAvailable(httpClient);

                    HttpResponseMessage response = await httpClient.GetAsync($"api/Automation/data/flow/{flowName}");

                    if (response.IsSuccessStatusCode)
                    {
                        string data = await response.Content.ReadAsStringAsync();
                        AutomationData = !string.IsNullOrEmpty(data) ? Newtonsoft.Json.JsonConvert.DeserializeObject<List<AutomationData>>(data) : null;
                    }
                };
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
            return AutomationData;
        }

        public async Task<LoginUserCredentials> GetLoginUserCredentialsByAlias(string alias)
        {
            if (LocalRun.IsActive)
            {
                if (
                    !string.IsNullOrWhiteSpace(alias)
                )
                {
                    return LocalRun
                        .LoginUserByRole(alias);
                }

                return LocalRun.LoginUser();
            }

            if (string.IsNullOrWhiteSpace(alias))
            {
                throw new ArgumentException(
                    "Login alias is required.",
                    nameof(alias));
            }

            var testCaseAssignmentId =
                TestContext.Parameters["TestCaseAssignmentId"];

            if (!int.TryParse(
                testCaseAssignmentId,
                out var assignmentId) ||
                assignmentId <= 0)
            {
                throw new InvalidOperationException(
                    "TestCaseAssignmentId is missing or invalid.");
            }

            var accessToken = AccessToken;

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                throw new InvalidOperationException(
                    "TestRunner service access token is missing.");
            }

            var apiUrl =
                _settingReader.GetSetting(
                    "AppSettings:AutomationAPI");

            if (string.IsNullOrWhiteSpace(apiUrl))
            {
                throw new InvalidOperationException(
                    "AppSettings:AutomationAPI is not configured.");
            }

            using var httpClient = new HttpClient
            {
                BaseAddress = new Uri(
                    apiUrl.TrimEnd('/') + "/")
            };

            httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue(
                    "application/json"));

            AttachAuthIfAvailable(httpClient);

            var requestUrl =
                $"api/LoginUser/test-case-assignment/" +
                $"{assignmentId}/resolve-alias" +
                $"?alias={Uri.EscapeDataString(alias.Trim())}";

            using var response =
                await httpClient.GetAsync(requestUrl);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Failed to resolve login alias '{alias}'. " +
                    $"TestCaseAssignmentId={assignmentId}. " +
                    $"HTTP {(int)response.StatusCode} " +
                    $"{response.ReasonPhrase}.");
            }

            var responseBody =
                await response.Content.ReadAsStringAsync();

            var credentials =
                JsonConvert.DeserializeObject<LoginUserCredentials>(
                    responseBody);

            if (credentials == null ||
                credentials.LoginUserId <= 0 ||
                string.IsNullOrWhiteSpace(credentials.UserName) ||
                string.IsNullOrWhiteSpace(credentials.Password))
            {
                throw new InvalidOperationException(
                    $"The API returned invalid credentials " +
                    $"for login alias '{alias}'.");
            }

            return credentials;
        }

        public int? SaveExecutionScreenshot(ExecutionScreenshotUpload screenshot)
        {
            //if (LocalRun.IsActive)
            //{
            //    return null;
            //}

            if (screenshot.ExecutionId <= 0)
            {
                NUnit.Framework.TestContext.WriteLine(
                    "SaveExecutionScreenshot skipped: " +
                    "ExecutionId was not supplied.");

                return null;
            }

            if (screenshot.TestCaseAssignmentId <= 0)
            {
                NUnit.Framework.TestContext.WriteLine(
                    "SaveExecutionScreenshot skipped: " +
                    "TestCaseAssignmentId was not supplied.");

                return null;
            }

            if (
                screenshot.FileBytes == null ||
                screenshot.FileBytes.Length == 0
            )
            {
                NUnit.Framework.TestContext.WriteLine(
                    "SaveExecutionScreenshot skipped: " +
                    "screenshot contains no image data.");

                return null;
            }

            try
            {
                var apiUrl =
                    _settingReader.GetSetting(
                        "AppSettings:AutomationAPI");

                if (string.IsNullOrWhiteSpace(apiUrl))
                {
                    NUnit.Framework.TestContext.WriteLine(
                        "SaveExecutionScreenshot failed: " +
                        "AppSettings:AutomationAPI is missing.");

                    return null;
                }

                using var httpClient =
                    new HttpClient();

                AttachAuthIfAvailable(
                    httpClient);

                using var form =
                    new MultipartFormDataContent();

                form.Add(
                     new StringContent(
                         screenshot.ExecutionId.ToString()),
                     "ExecutionId");

                if (screenshot.ExecutionTestCaseId.HasValue)
                {
                    form.Add(
                        new StringContent(
                            screenshot.ExecutionTestCaseId.Value.ToString()),
                        "ExecutionTestCaseId");
                }

                form.Add(
                    new StringContent(
                        screenshot.TestCaseAssignmentId.ToString()),
                    "TestCaseAssignmentId");

                if (screenshot.WorkflowLeaseToken.HasValue)
                {
                    form.Add(
                        new StringContent(
                            screenshot.WorkflowLeaseToken.Value.ToString("D")),
                        "WorkflowLeaseToken");
                }

                if (screenshot.TestCaseExecutionLogId.HasValue)
                {
                    form.Add(
                        new StringContent(
                            screenshot
                                .TestCaseExecutionLogId
                                .Value
                                .ToString()),
                        "TestCaseExecutionLogId");
                }

                if (!string.IsNullOrWhiteSpace(
                    screenshot.Caption))
                {
                    form.Add(
                        new StringContent(
                            screenshot.Caption),
                        "Caption");
                }

                using var fileContent =
                    new ByteArrayContent(
                        screenshot.FileBytes);

                fileContent.Headers.ContentType =
                    new MediaTypeHeaderValue(
                        screenshot.ContentType);

                form.Add(
                    fileContent,
                    "File",
                    screenshot.FileName);

                using var request =
                    new HttpRequestMessage(
                        HttpMethod.Post,
                        $"{apiUrl.TrimEnd('/')}/" +
                        "api/ExecutionScreenshot")
                    {
                        Content =
                            form
                    };

                using var response =
                    httpClient
                        .SendAsync(
                            request)
                        .GetAwaiter()
                        .GetResult();

                var responseBody =
                    response.Content
                        .ReadAsStringAsync()
                        .GetAwaiter()
                        .GetResult();

                if (!response.IsSuccessStatusCode)
                {
                    NUnit.Framework.TestContext.WriteLine(
                        $"SaveExecutionScreenshot failed: " +
                        $"{(int)response.StatusCode} " +
                        $"{response.ReasonPhrase}. " +
                        $"ExecutionId={screenshot.ExecutionId}, " +
                        $"TestCaseAssignmentId=" +
                        $"{screenshot.TestCaseAssignmentId}. " +
                        $"Response={responseBody}");

                    return null;
                }

                var result =
                    JsonConvert.DeserializeAnonymousType(
                        responseBody,
                        new
                        {
                            ExecutionScreenshotId = 0,
                            DocumentId = 0
                        });

                if (
                    result == null ||
                    result.ExecutionScreenshotId <= 0
                )
                {
                    NUnit.Framework.TestContext.WriteLine(
                        "SaveExecutionScreenshot failed: " +
                        "API did not return a valid " +
                        "ExecutionScreenshotId.");

                    return null;
                }

                return result.ExecutionScreenshotId;
            }
            catch (Exception ex)
            {
                NUnit.Framework.TestContext.WriteLine(
                    $"SaveExecutionScreenshot failed: " +
                    $"{ex.Message}");

                return null;
            }
        }


    }
}

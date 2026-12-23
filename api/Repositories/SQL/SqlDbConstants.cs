namespace AutomationAPI.Repositories.SQL
{
    public static class SqlDbConstants
    {
        public const string appid = "AACEBFA6-8862-490D-AD9A-CF1FACAFB740";

        //User and Usr Role Stored Procedures
        public const string UserExists = "aut.usp_User_Exists";
        public const string GetAllUsers = "[aut].[usp_GetAllUsers]";
        public const string GetAllUsersNew = "[aut].[usp_GetAllUsersNew]";
        public const string GetUserById = "[aut].[usp_GetUserById]";
        public const string GetUserByIdNew = "[aut].[usp_GetUserByIdNew]";
        public const string CreateUser = "[aut].[usp_CreateUser]";
        public const string UpdateUser = "[aut].[usp_UpdateUser]";
        public const string UpdateUserProfile = "[aut].[usp_UpdateUserProfile]";
        public const string DeleteUser = "[aut].[usp_DeleteUser]";
        public const string SetUserActiveStatus = "[aut].[usp_SetUserActiveStatus]";
        public const string UserGetForPasswordChange = "aut.usp_UserGetForPasswordChange";
        public const string ChangePassword = "aut.usp_ChangePassword";

        public const string GetUserRoles = "[aut].[usp_GetUserRoles]";
        public const string FilterAllUsers = "[aut].[usp_GetFilteredUsers]";
        public const string RegisterUser = "[aut].[usp_RegisterUser]";
        public const string GetUserStatuses = "[aut].[usp_GetUserStatuses]";
        public const string GetTimeZones = "[aut].[usp_GetTimeZones]";
        public const string GetPriorityStatus = "[aut].[usp_GetPriorityStatus]";
        public const string GetUsernameByEmail = "[aut].[usp_GetUsernameByEmail]";
        public const string ForgotPassword = "[aut].[usp_ForgotPassword]";
        public const string ResetPassword = "[aut].[usp_ResetPassword]";
        public const string GetUserByUsername = "[aut].[usp_GetUserByUsername]";
        public const string UpdateLastLogin = "[aut].[usp_UpdateLastLogin]";
        public const string GetUserByEmail = "[aut].[usp_GetUserByEmail]";

        public const string UserGetByResetToken =
            "[aut].[usp_UserGetByResetToken]";

        public const string SyncEntraProfile =
            "aut.usp_UserSyncEntraProfile";


        //Automation Data
        public const string GetAutomationData = "[aut].[usp_GetAutomationData]";
        public const string GetAutomationDataByFlowName = "[aut].[usp_GetAutomationDataByFlowName]";
        public const string InsertAutomationData = "[aut].[usp_InsertAutomationData]";
        public const string UpdateAutomationData = "[aut].[usp_UpdateAutomationData]";
        public const string DeleteAutomationData = "[aut].[usp_DeleteAutomationData]";

        public const string GetAutomationDataSection = "[aut].[usp_get_AutomationDataSection]";
        public const string GetAutomationFlowNames = "[aut].[usp_get_AutomationFlowNames]";
        public const string InsertAutomationDataSection = "[aut].[usp_InsertAutomationDataSection]";
        public const string UpdateAutomationDataSections = "[aut].[usp_UpdateAutomationDataSections]";
        public const string DeleteAutomationDataSection = "[aut].[usp_DeleteAutomationDataSection]";
        public const string CountAutomationDataForSection = "[aut].[usp_CountAutomationDataForSection]";
        public const string DeleteAutomationDataSectionCascade = "[aut].[usp_DeleteAutomationDataSectionCascade]";
        public const string GetAutomationDataById = "[aut].[usp_GetAutomationDataById]";

        public const string UpsertModelSections = "[aut].[usp_UpsertModelSections]";
        public const string TestDataGetMyTestCases = "[aut].[usp_TestDataGetMyTestCases]";
        public const string TestDataResolveAssignment = "[aut].[usp_TestDataResolveAssignment]";
        public const string TestCaseDataGet = "[aut].[usp_TestCaseDataGet]";
        public const string TestCaseDataSave = "[aut].[usp_TestCaseDataSave]";
        public const string TestCaseDataGetCopySources = "[aut].[usp_TestCaseDataGetCopySources]";


        // Test Sceenshots
        public const string InsertTestScreenshot = "[aut].[usp_InsertTestScreenshot]";
        public const string BulkInsertTestScreenshots = "[aut].[usp_BulkInsertTestScreenshots]";
        public const string GetScreenshotsByAssignmentTestCaseId = "[aut].[usp_GetScreenshotsByAssignmentTestCaseId]";
        public const string GetScreenshotById = "[aut].[usp_GetScreenshotById]";


        //Test Case Assignments
        public const string CreateOrUpdateAssignmentWithTestCases = "[aut].[usp_CreateOrUpdateAssignmentWithTestCases]";
        public const string GetTestCasesByAssignmentNameAndUser = "[aut].[usp_GetTestCasesByAssignmentNameAndUser]";
        public const string GetAssignedTestCasesForLibraryAndEnvironment = "[aut].[usp_GetAssignedTestCasesForLibraryAndEnvironment]";
        public const string GetAssignedTestCasesForLibraryAndRelease = "[aut].[usp_GetAssignedTestCasesForLibraryAndRelease]";
        public const string GetAssignmentReleaseLifecycle = "[aut].[usp_GetAssignmentReleaseLifecycle]";
        public const string GetAllAssignedTestCasesForRelease = "[aut].[usp_GetAllAssignedTestCasesForRelease]";
        public const string GetAllAssignedTestCasesInLibrary = "[aut].[usp_GetAllAssignedTestCasesInLibrary]";
        public const string GetTestCaseAssignmentsByUser = "[aut].[usp_GetTestCaseAssignmentsByUser]";

        public const string UpdateAssignedTestCaseStatus = "[aut].[usp_UpdateAssignedTestCaseStatus]";

        //New Queue Implementation

        public const string AssignmentTestCaseIdList = "[aut].[AssignmentTestCaseIdList]";
        public const string SingleRunTestCaseNow = "[aut].[usp_SingleRunTestCaseNow]";
        public const string BulkRunTestCasesNow = "[aut].[usp_BulkRunTestCasesNow]";
        public const string ScheduleSingleTestCase = "[aut].[usp_ScheduleSingleTestCase]";
        public const string BulkScheduleTestCases = "[aut].[usp_BulkScheduleTestCases]";
        public const string GetPendingExecutionQueues = "[aut].[usp_GetPendingExecutionQueues]";
        public const string UpdateQueueStatus = "[aut].[usp_UpdateQueueStatus]";


        //Test Case Execution Logs
        public const string AddTestCaseExecutionLog =
            "[aut].[usp_AddTestCaseExecutionLog]";

        public const string GetExecutionLogsById =
            "[aut].[usp_GetExecutionLogsById]";

        public const string GetReleaseExecutionLogs =
            "[aut].[usp_GetReleaseExecutionLogs]";


        // Release Management

        public const string CreateRelease = "[aut].[usp_CreateRelease]";
        public const string UpdateRelease = "[aut].[usp_UpdateRelease]";
        public const string GetAllReleases = "[aut].[usp_GetAllRelease]";
        public const string GetReleaseById = "[aut].[usp_GetReleaseById]";
        public const string ActivateRelease = "[aut].[usp_ActivateRelease]";
        public const string SignOffRelease = "[aut].[usp_ReleaseSignOff]";
        public const string GetReleaseSignOffHistory = "[aut].[usp_ReleaseSignOff_GetByRelease]";
        public const string ReleaseSetFolderPath = "[aut].[usp_Release_SetFolderPath]";
        public const string DeleteRelease = "[aut].[usp_DeleteRelease]";

        // Release Notification
        public const string ReleaseNotificationAdd = "[aut].[usp_ReleaseNotification_Add]";
        public const string ReleaseNotificationGetByRelease = "[aut].[usp_ReleaseNotification_GetByRelease]";
        public const string ReleaseNotificationMarkSent = "[aut].[usp_ReleaseNotification_MarkSent]";

        // Test Execution Failure Notification (Scheduled runs only)
        public const string TestExecutionNotificationAdd = "[aut].[usp_TestExecutionNotification_Add]";
        public const string TestExecutionNotificationMarkSent = "[aut].[usp_TestExecutionNotification_MarkSent]";

        // Recurring Schedule
        public const string RecurringScheduleCreate = "[aut].[usp_RecurringSchedule_Create]";
        public const string RecurringScheduleGetAll = "[aut].[usp_ExecutionSchedule_GetAll]";
        public const string RecurringScheduleSetActive = "[aut].[usp_RecurringSchedule_SetActive]";
        public const string ExecutionScheduleSetActive = "[aut].[usp_ExecutionSchedule_SetActive]";
        public const string RecurringScheduleDelete = "[aut].[usp_RecurringSchedule_Delete]";
        public const string ExecutionScheduleDelete = "[aut].[usp_ExecutionSchedule_Delete]";
        public const string RecurringScheduleGetDue = "[aut].[usp_RecurringSchedule_GetDue]";
        public const string RecurringScheduleMarkRun = "[aut].[usp_RecurringSchedule_MarkRun]";
        public const string RecurringScheduleGetEligibleTestCaseIds = "[aut].[usp_RecurringSchedule_GetEligibleTestCaseIds]";
        public const string RecurringScheduleGetAssignmentOptions = "[aut].[usp_RecurringSchedule_GetAssignmentOptions]";
        public const string RecurringScheduleAddRunHistory = "[aut].[usp_RecurringSchedule_AddRunHistory]";
        public const string RecurringScheduleResolvePendingRunHistory = "[aut].[usp_RecurringSchedule_ResolvePendingRunHistory]";
        public const string RecurringScheduleGetRunHistory = "[aut].[usp_RecurringSchedule_GetRunHistory]";
        public const string RecurringScheduleGetById = "[aut].[usp_RecurringSchedule_GetById]";
        public const string CheckExecutionScheduleExistsById = "[aut].[usp_CheckExecutionScheduleExistsById]";
        public const string RecurringScheduleUpdate = "[aut].[usp_RecurringSchedule_Update]";

        public const string RecurringScheduleGetExecutionHistory = "aut.usp_RecurringSchedule_GetExecutionHistory";


        // Environment Management
        public const string EnvironmentCreate = "[aut].[usp_EnvironmentCreate]";
        public const string EnvironmentGetAll = "[aut].[usp_EnvironmentGetAll]";
        public const string EnvironmentGetById = "[aut].[usp_EnvironmentGetById]";
        public const string EnvironmentUpdate = "[aut].[usp_EnvironmentUpdate]";
        public const string EnvironmentSoftDelete = "[aut].[usp_EnvironmentSoftDelete]";
        public const string EnvironmentHardDelete = "[aut].[usp_EnvironmentHardDelete]";

        public const string LoginUserResolveLoginAlias =
            "aut.usp_LoginUser_ResolveLoginAlias";

        // Login User Management (per-environment credentials, selected explicitly at Run
        // Now/Schedule time
        public const string LoginUserCreate = "[aut].[usp_LoginUserCreate]";

        public const string LoginUserUpdateSecretId = "aut.usp_LoginUserUpdateSecretId";

        public const string LoginUserUpdate = "[aut].[usp_LoginUserUpdate]";
        public const string LoginUserSoftDelete = "[aut].[usp_LoginUserSoftDelete]";
        public const string LoginUserHardDelete = "[aut].[usp_LoginUserHardDelete]";
        public const string LoginUserGetByEnvironment = "[aut].[usp_LoginUser_GetByEnvironment]";
        public const string LoginUserGetByEnvironmentAndPortalUser = "[aut].[usp_LoginUser_GetByEnvironmentAndPortalUser]";
        public const string LoginUserGetSecretId = "aut.usp_LoginUserGetSecretId";
        public const string LoginUserGetCredentials = "[aut].[usp_LoginUserGetCredentials]";
        public const string LoginUserResolveByRole = "[aut].[usp_LoginUserResolveByRole]";
        public const string LoginUserGetById = "[aut].[usp_LoginUserGetById]";

        // Activity Log
        public const string ActivityLogInsert = "[aut].[usp_ActivityLog_Insert]";
        public const string ActivityLogGetPaged = "[aut].[usp_ActivityLog_GetPaged]";
        public const string ActivityLogGetDistinctEntityTypes = "[aut].[usp_ActivityLog_GetDistinctEntityTypes]";

        // TestSuite Repository
        public const string TestSuiteGetAll = "[aut].[usp_TestSuite_GetAll]";

        public const string TestSuiteGetById = "[aut].[usp_TestSuite_GetById]";

        public const string TestSuiteCreate = "[aut].[usp_TestSuite_Create]";

        public const string TestSuiteApprove = "[aut].[usp_TestSuite_Approve]";

        public const string TestSuiteReject = "[aut].[usp_TestSuite_Reject]";

        public const string TestSuiteDelete = "[aut].[usp_TestSuite_Delete]";

        public const string TestSuiteUpdateReleaseNotes = "[aut].[usp_TestSuite_UpdateReleaseNotes]";

        //
        // RELEASE TEST SUITE
        //

        public const string ReleaseTestSuiteGet =
            "aut.usp_ReleaseTestSuite_Get";

        public const string ReleaseTestSuiteAdd =
            "aut.usp_ReleaseTestSuite_Add";

        public const string ReleaseTestSuiteDelete =
            "aut.usp_ReleaseTestSuite_Delete";

        public const string ReleaseTestSuiteCount =
            "aut.usp_ReleaseTestSuite_Count";

        //
        // RELEASE TEST CASE
        //

        public const string ReleaseTestCaseGet =
            "aut.usp_ReleaseTestCase_Get";

        public const string ReleaseTestCaseAdd =
            "aut.usp_ReleaseTestCase_Add";

        public const string ReleaseTestCaseDelete =
            "aut.usp_ReleaseTestCase_Delete";

        public const string ReleaseTestCaseCount =
            "aut.usp_ReleaseTestCase_Count";

        //
        // RELEASE SUMMARY
        //

        public const string ReleaseEstimatedDuration =
            "aut.usp_Release_EstimatedDuration";

        public const string TestCaseGetAll =
            "aut.usp_TestCase_GetAll";

        public const string TestCaseGetById =
            "aut.usp_TestCase_GetById";

        public const string TestCaseGetByTestSuite =
            "aut.usp_TestCase_GetByTestSuite";
        public const string ReleaseTestCaseInsert =
            "aut.usp_ReleaseTestCase_Insert";

        public const string ReleaseTestSuiteInsert =
            "aut.usp_ReleaseTestSuite_Insert";

        public const string ReleaseSyncTestSuites =
            "aut.usp_Release_SyncTestSuites";

        public const string ReleaseSyncTestCases =
            "aut.usp_Release_SyncTestCases";

        public const string ReleaseToggleStatus =
            "aut.usp_Release_ToggleStatus";

        public const string TestCaseTypeGetAll =
            "aut.usp_TestCaseType_GetAll";

        public const string RecurringScheduleGetTargets =
            "aut.usp_RecurringSchedule_GetTargets";

        public const string GetReleasesByEnvironment =
            "aut.usp_TestCaseAssignment_GetReleasesByEnvironment";

        public const string GetEnvironments =
            "aut.usp_TestCaseAssignment_GetEnvironments";

        public const string GetTestSuitesByRelease =
            "aut.usp_TestCaseAssignment_GetTestSuitesByRelease";

        public const string GetTestCasesByTestSuite =
            "aut.usp_TestCaseAssignment_GetTestCasesByTestSuite";

        public const string GetAssignmentsByRelease =
            "aut.usp_TestCaseAssignment_GetAssignmentsByRelease";

        public const string DashboardGetReleaseSummary =
            "aut.usp_Dashboard_GetReleaseSummary";

        public const string DashboardGetExecutionResults =
            "aut.usp_Dashboard_GetExecutionResults";

        public const string DashboardGetSummary =
            "aut.usp_Dashboard_GetSummary";

        public const string DashboardGetExecutionTrend =
            "aut.usp_Dashboard_GetExecutionTrend";

        public const string DashboardGetResults =
            "aut.usp_Dashboard_GetResults";

        public const string DashboardGetReleases =
            "aut.usp_Dashboard_GetReleases";

        public const string DashboardGetExecutionOverview =
            "aut.usp_Dashboard_GetExecutionOverview";

        public const string DashboardGetExecutionDetails =
            "aut.usp_Dashboard_GetExecutionDetails";

        public const string DashboardGetExecutionLogs =
            "aut.usp_DashboardGetExecutionLogs";

        public const string NavigationGetByUser =
            "aut.usp_NavigationGetByUser";

        public const string GetAssignedReleasesForUser =
            "[aut].[usp_GetAssignedReleasesForUser]";

        public const string GetReleaseExecutionGrid =
            "aut.usp_GetReleaseExecutionGrid";

        public const string GetExecutionHistoryByType =
            "aut.usp_GetExecutionHistoryByType";

        public const string GetReleaseForExecution =
            "aut.usp_GetReleaseForExecution";

        public const string GetTestSuiteExecutionGrid =
            "aut.usp_TestSuiteExecutionGrid_Get";

        public const string GetTestSuiteForExecution =
            "aut.usp_TestSuiteExecution_Get";

        public const string GetAssignmentsForUser =
            "[aut].[usp_GetAssignmentsForUser]";

        public const string GetReleaseExecutionSummary =
            "[aut].[usp_GetReleaseExecutionSummary]";

        public const string GetReleaseTestCases =
            "[aut].[usp_GetReleaseTestCases]";

        public const string GetMyEnvironments =
            "[aut].[usp_GetMyEnvironments]";

        public const string TCEGetReleasesByEnvironment =
            "[aut].[usp_GetReleasesByEnvironment]";

        public const string DocumentInsert =
            "[aut].[usp_InsertDocument]";

        public const string DocumentGetById =
            "aut.usp_GetDocumentById";

        public const string DashboardGetEnvironments =
            "[aut].[usp_Dashboard_GetEnvironments]";

        public const string DashboardGetReleasesByEnvironment =
            "[aut].[usp_Dashboard_GetReleasesByEnvironment]";

        public const string RecurringScheduleGetFilterOptionsExecutionTypes =
            "aut.usp_RecurringSchedule_GetFilterOptions_ExecutionTypes";

        public const string RecurringScheduleGetFilterOptionsReleases =
            "aut.usp_RecurringSchedule_GetFilterOptions_Releases";

        public const string RecurringScheduleGetFilterOptionsTestSuites =
            "aut.usp_RecurringSchedule_GetFilterOptions_TestSuites";

        public const string RecurringScheduleGetFilterOptionsEnvironments =
            "aut.usp_RecurringSchedule_GetFilterOptions_Environments";

        public const string IntervalUnitGetAll =
            "aut.usp_IntervalUnit_GetAll";

        public const string IntervalUnitExists =
            "aut.usp_IntervalUnit_Exists";

        public const string IntervalUnitGetName =
            "aut.usp_IntervalUnit_GetName";

        public const string ReleaseManagementReleaseGetAll =
            "aut.usp_ReleaseManagement_Release_GetAll";

        public const string ReleaseManagementReleaseGetById =
            "aut.usp_ReleaseManagement_Release_GetById";

        public const string ReleaseManagementReleaseInsert =
            "aut.usp_ReleaseManagement_Release_Insert";

        public const string ReleaseManagementReleaseUpdate =
            "aut.usp_ReleaseManagement_Release_Update";

        public const string ReleaseManagementEnvironmentGet =
            "aut.usp_ReleaseManagement_Environment_Get";

        public const string ReleaseManagementTestSuiteGet =
            "aut.usp_ReleaseManagement_TestSuite_Get";

        public const string ReleaseManagementTestCaseGet =
            "aut.usp_ReleaseManagement_TestCase_Get";

        public const string ReleaseManagementTestCaseBySuiteGet =
            "aut.usp_ReleaseManagement_TestCase_GetByTestSuite";

        public const string ReleaseManagementTestCaseTypeGet =
            "aut.usp_ReleaseManagement_TestCaseType_Get";

        public const string ReleaseManagementDelete =
            "aut.usp_ReleaseManagement_Composition_Delete";

        public const string ReleaseWorkflowSave =
            "aut.usp_ReleaseWorkflow_Save";

        public const string ReleaseWorkflowGetByReleaseId =
            "aut.usp_ReleaseWorkflow_GetByReleaseId";

        public const string ReleaseManagementToggleStatus =
            "aut.usp_ReleaseManagement_Release_ToggleStatus";

        public const string ReleaseManagementReleaseDelete =
            "aut.usp_ReleaseManagement_Release_Delete";

        public const string GetTestCaseAssignmentUsers =
            "aut.usp_TestCaseAssignment_User_Get";

        public const string UnassignTestCase =
            "aut.usp_TestCaseAssignment_Unassign";

        public const string GetTestCaseAssignmentHistoryByEnvironmentAndRelease =
            "[aut].[usp_TestCaseAssignment_History_GetByEnvironmentAndRelease]";

        public const string GetTestCaseAssignmentHistoryByAssignmentId =
            "[aut].[usp_TestCaseAssignment_History_GetByAssignmentId]";

        public const string ReleaseManagementReleaseActivate =
            "aut.usp_ReleaseManagement_Release_Activate";

        public const string TestDataManagementGetData =
            "[aut].[usp_TestDataManagement_GetData]";

        public const string TestDataManagementSaveData =
            "[aut].[usp_TestDataManagement_SaveData]";

        public const string TestDataManagementGetCopySources =
            "[aut].[usp_TestDataManagement_GetCopySources]";

        public const string AuthenticationTypeGetAll =
            "aut.usp_AuthenticationType_GetAll";

        public const string LoginUserGetCredentialReleases =
            "aut.usp_LoginUser_GetCredentialReleases";
        public const string LoginUserGetAssignmentReleases =
            "aut.usp_LoginUser_GetAssignmentReleases";

        public const string LoginUserGetTestCaseAssignments =
            "aut.usp_LoginUser_GetTestCaseAssignments";

        public const string LoginUserGetAssignmentsByRelease =
            "aut.usp_LoginUser_GetAssignmentsByRelease";

        public const string LoginUserGetRequiredLoginMetadata =
            "aut.usp_LoginUser_GetRequiredLoginMetadata";

        public const string LoginUserSaveLoginAliasAssignments =
            "aut.usp_LoginUser_SaveLoginAliasAssignments";

        public const string LoginUserGetAssignedLoginAliases =
            "aut.usp_LoginUser_GetAssignedLoginAliases";

        public const string LoginUserSaveTestCaseAssignments =
            "aut.usp_LoginUser_SaveTestCaseAssignments";

        public const string LoginUserGetConfigurationSummary =
            "aut.usp_LoginUser_GetConfigurationSummary";

        public const string LoginUserGetCredentialsByTestCaseAssignment =
            "aut.usp_LoginUser_GetCredentialsByTestCaseAssignment";

        public const string LoginUserRoleGetAll =
            "aut.usp_LoginUserRoleGetAll";

        public const string InsertExecutionScreenshot =
            "[aut].[usp_InsertExecutionScreenshot]";

        public const string GetExecutionScreenshots =
            "[aut].[usp_GetExecutionScreenshots]";

        public const string GetExecutionScreenshotById =
            "[aut].[usp_GetExecutionScreenshotById]";

        public const string GetTestCaseExecutionHistory =
            "aut.usp_TestCaseExecutionHistoryGet";

        public const string GetTestCaseExecutionHistoryDetails =
            "aut.usp_TestCaseExecutionHistoryDetailsGet";

        public const string GetExecutionHistoryScreenshotContent =
            "aut.usp_TestCaseExecutionHistoryScreenshotContentGet";

        public const string GetTestCaseAssignmentEnvironment =
            "aut.usp_TestCaseAssignmentEnvironmentGet";

        public const string GetReleaseTestCasesByTestSuite =
            "aut.usp_TestCaseAssignment_GetReleaseTestCasesByTestSuite";

        public const string GetUserByEntraIdentity =
            "aut.usp_UserGetByEntraIdentity";

        public const string LinkEntraIdentity =
            "aut.usp_UserLinkEntraIdentity";

        public const string CreateSsoUser =
            "aut.usp_UserCreateFromSso";

        public const string GetExecutionDashboardStats =
            "aut.usp_GetExecutionDashboardStats";

        public const string GetExecutionHistoryDetailsByType =
            "aut.usp_ExecutionHistoryDetailsGet";

    }
}

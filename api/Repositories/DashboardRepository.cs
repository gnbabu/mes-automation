using System.Data;
using Microsoft.Data.SqlClient;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;

namespace AutomationAPI.Repositories
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly SqlDataAccessHelper _sqlDataAccessHelper;

        public DashboardRepository(
            SqlDataAccessHelper sqlDataAccessHelper)
        {
            _sqlDataAccessHelper = sqlDataAccessHelper;
        }

        public async Task<IEnumerable<DashboardResult>>
            GetResultsAsync(
                int releaseId,
                int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@EnvironmentId",
                    environmentId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.DashboardGetResults,
                parameters,
                reader => new DashboardResult
                {
                    ExecutionId =
                        reader.GetNullableInt(
                            "ExecutionId"),

                    TestCaseAssignmentId =
                        reader.GetNullableInt(
                            "TestCaseAssignmentId") ?? 0,

                    ReleaseId =
                        reader.GetNullableInt(
                            "ReleaseId") ?? 0,

                    EnvironmentId =
                        reader.GetNullableInt(
                            "EnvironmentId") ?? 0,

                    TestCaseId =
                        reader.GetNullableInt(
                            "TestCaseId") ?? 0,

                    TestCaseName =
                        reader.GetNullableString(
                            "TestCaseName"),

                    TestCaseDescription =
                        reader.GetNullableString(
                            "TestCaseDescription"),

                    EnvironmentName =
                        reader.GetNullableString(
                            "EnvironmentName"),

                    Priority =
                        reader.GetNullableString(
                            "Priority"),

                    AssignmentStatus =
                        reader.GetNullableString(
                            "AssignmentStatus"),

                    DurationSeconds =
                        reader.GetNullableDecimal(
                            "DurationSeconds"),

                    StartTime =
                        reader.GetNullableDateTime(
                            "StartTime"),

                    EndTime =
                        reader.GetNullableDateTime(
                            "EndTime"),

                    AssignedUserId =
                        reader.GetNullableGuid(
                            "AssignedUserId"),

                    AssignedUserName =
                        reader.GetNullableString(
                            "AssignedUserName"),

                    HasScreenshots =
                        reader.GetNullableBool(
                            "HasScreenshots") ?? false,

                    HasLogs =
                        reader.GetNullableBool(
                            "HasLogs") ?? false
                });
        }

        public async Task<IEnumerable<DashboardTrend>> GetExecutionTrendAsync(
                int releaseId,
                int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@EnvironmentId",
                    environmentId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.DashboardGetExecutionTrend,
                parameters,
                reader => new DashboardTrend
                {
                    ExecutionDate =
                        reader.GetNullableDateTime(
                            "ExecutionDate")
                        ?? DateTime.MinValue,

                    PassedCount =
                        reader.GetNullableInt(
                            "PassedTests") ?? 0,

                    FailedCount =
                        reader.GetNullableInt(
                            "FailedTests") ?? 0,

                    RunningCount =
                        reader.GetNullableInt(
                            "RunningTests") ?? 0,

                    SkippedCount =
                        reader.GetNullableInt(
                            "SkippedTests") ?? 0
                });
        }

        public async Task<DashboardExecutionOverview> GetExecutionOverviewAsync(int releaseId, int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@EnvironmentId",
                    environmentId)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.DashboardGetExecutionOverview,
                    parameters,
                    reader => new DashboardExecutionOverview
                    {
                        TotalTests =
                            reader.GetNullableInt(
                                "TotalTests") ?? 0,

                        PassedTests =
                            reader.GetNullableInt(
                                "PassedTests") ?? 0,

                        FailedTests =
                            reader.GetNullableInt(
                                "FailedTests") ?? 0,

                        SkippedTests =
                            reader.GetNullableInt(
                                "SkippedTests") ?? 0,

                        RunningTests =
                            reader.GetNullableInt(
                                "RunningTests") ?? 0,

                        NotStartedTests =
                            reader.GetNullableInt(
                                "NotStartedTests") ?? 0,

                        PassedPercentage =
                            reader.GetNullableDecimal(
                                "PassedPercentage") ?? 0,

                        FailedPercentage =
                            reader.GetNullableDecimal(
                                "FailedPercentage") ?? 0,

                        SkippedPercentage =
                            reader.GetNullableDecimal(
                                "SkippedPercentage") ?? 0,

                        RunningPercentage =
                            reader.GetNullableDecimal(
                                "RunningPercentage") ?? 0,

                        NotStartedPercentage =
                            reader.GetNullableDecimal(
                                "NotStartedPercentage") ?? 0
                    });

            return result.FirstOrDefault()
                   ?? new DashboardExecutionOverview();
        }

        public async Task<DashboardExecutionDetails> GetExecutionDetailsAsync(
            int releaseId,
            int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@EnvironmentId",
                    environmentId)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.DashboardGetExecutionDetails,
                    parameters,
                    reader => new DashboardExecutionDetails
                    {
                        StartTime =
                            reader.GetNullableDateTime(
                                "StartTime"),

                        EndTime =
                            reader.GetNullableDateTime(
                                "EndTime"),

                        ExecutionDuration =
                            reader.GetNullableString(
                                "ExecutionDuration"),

                        TestersInvolved =
                            reader.GetNullableInt(
                                "TestersInvolved") ?? 0,

                        AverageTestDuration =
                            reader.GetNullableString(
                                "AverageTestDuration")
                    });

            return result.FirstOrDefault()
                   ?? new DashboardExecutionDetails();
        }

        public async Task<DashboardSummary> GetSummaryAsync(
            int releaseId,
            int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@EnvironmentId",
                    environmentId)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.DashboardGetSummary,
                    parameters,
                    reader => new DashboardSummary
                    {
                        TotalTests =
                            reader.GetNullableInt(
                                "TotalTests") ?? 0,

                        PassedTests =
                            reader.GetNullableInt(
                                "PassedTests") ?? 0,

                        FailedTests =
                            reader.GetNullableInt(
                                "FailedTests") ?? 0,

                        RunningSkippedTests =
                            reader.GetNullableInt(
                                "RunningSkippedTests") ?? 0,

                        TotalTestsChangePercent =
                            reader.GetNullableDecimal(
                                "TotalTestsChangePercent") ?? 0,

                        PassedChangePercent =
                            reader.GetNullableDecimal(
                                "PassedChangePercent") ?? 0,

                        FailedChangePercent =
                            reader.GetNullableDecimal(
                                "FailedChangePercent") ?? 0,

                        RunningSkippedChangePercent =
                            reader.GetNullableDecimal(
                                "RunningSkippedChangePercent") ?? 0,

                        ReleaseName =
                            reader.GetNullableString(
                                "ReleaseName") ?? string.Empty,

                        ReleaseVersion =
                            reader.GetNullableString(
                                "ReleaseVersion") ?? string.Empty,

                        ReleaseLifecycle =
                            reader.GetNullableString(
                                "ReleaseLifecycle") ?? string.Empty
                    });

            return result.FirstOrDefault()
                ?? new DashboardSummary();
        }

        public async Task<IEnumerable<DashboardRelease>>
            GetReleasesAsync()
        {
            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.DashboardGetReleases,
                null,
                reader => new DashboardRelease
                {
                    ReleaseId =
                        reader.GetNullableInt("ReleaseId") ?? 0,

                    ReleaseName =
                        reader.GetNullableString("ReleaseName"),

                    Version =
                        reader.GetNullableString("Version"),

                    ReleaseLifecycle =
                        reader.GetNullableString("ReleaseLifecycle")
                });
        }

        public async Task<IEnumerable<DashboardExecutionLog>> GetExecutionLogsAsync(int releaseId, int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    SqlDbType.Int)
                {
                    Value = releaseId
                },

                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                }
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.DashboardGetExecutionLogs,
                parameters,
                reader => new DashboardExecutionLog
                {
                    ExecutionLogId =
                        reader.GetNullableLong(
                            "ExecutionLogId") ?? 0,

                    ExecutionId =
                        reader.GetNullableInt(
                            "ExecutionId") ?? 0,

                    TestCaseAssignmentId =
                        reader.GetNullableInt(
                            "TestCaseAssignmentId") ?? 0,

                    StepName =
                        reader.GetNullableString(
                            "StepName") ?? string.Empty,

                    Message =
                        reader.GetNullableString(
                            "LogMessage") ?? string.Empty,

                    LogLevel =
                        reader.GetNullableString(
                            "LogLevel") ?? string.Empty,

                    ExecutionStatus =
                        reader.GetNullableString(
                            "ExecutionStatus") ?? string.Empty,

                    ScreenshotId =
                        reader.GetNullableInt(
                            "ScreenshotId"),

                    ErrorStackTrace =
                        reader.GetNullableString(
                            "ErrorStackTrace"),

                    CreatedDateTime =
                        reader.GetNullableDateTime(
                            "CreatedDateTime")
                        ?? DateTime.MinValue
                });
        }

        public async Task<IEnumerable<DashboardEnvironment>>
            GetEnvironmentsAsync()
        {
            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.DashboardGetEnvironments,
                null,
                reader => new DashboardEnvironment
                {
                    EnvironmentId =
                        reader.GetNullableInt("EnvironmentId") ?? 0,

                    EnvironmentName =
                        reader.GetNullableString("EnvironmentName")
                });
        }

        public async Task<IEnumerable<DashboardRelease>>
            GetReleasesByEnvironmentAsync(
                int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    environmentId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.DashboardGetReleasesByEnvironment,
                parameters,
                reader => new DashboardRelease
                {
                    ReleaseId =
                        reader.GetNullableInt("ReleaseId") ?? 0,

                    ReleaseName =
                        reader.GetNullableString("ReleaseName"),

                    Version =
                        reader.GetNullableString("Version"),

                    ReleaseLifecycle =
                        reader.GetNullableString("ReleaseLifecycle")
                });
        }


    }
}
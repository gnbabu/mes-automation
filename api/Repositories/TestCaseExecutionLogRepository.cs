using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class TestCaseExecutionLogRepository
        : ITestCaseExecutionLogRepository
    {
        private readonly SqlDataAccessHelper _db;

        public TestCaseExecutionLogRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<long> AddAsync(TestCaseExecutionLog log)
        {
            ArgumentNullException.ThrowIfNull(log);

            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionId",
                    log.ExecutionId),

                new SqlParameter(
                    "@ExecutionTestCaseId",
                    (object?)log.ExecutionTestCaseId
                        ?? DBNull.Value),

                new SqlParameter(
                    "@TestCaseAssignmentId",
                    log.TestCaseAssignmentId),

                new SqlParameter(
                    "@WorkflowLeaseToken",
                    (object?)log.WorkflowLeaseToken
                        ?? DBNull.Value),

                new SqlParameter(
                    "@StepName",
                    log.StepName),

                new SqlParameter(
                    "@LogMessage",
                    log.LogMessage),

                new SqlParameter(
                    "@LogLevel",
                    log.LogLevel.ToString()),

                new SqlParameter(
                    "@ExecutionStatus",
                    log.ExecutionStatus.ToString()),

                new SqlParameter(
                    "@ScreenshotId",
                    (object?)log.ScreenshotId
                        ?? DBNull.Value),

                new SqlParameter(
                    "@ErrorStackTrace",
                    (object?)log.ErrorStackTrace
                        ?? DBNull.Value)
            };

            return await _db.ExecuteScalarAsync<long>(
                SqlDbConstants.AddTestCaseExecutionLog,
                parameters);
        }

        public async Task<IEnumerable<TestCaseExecutionLog>>
            GetByTestCaseAssignmentAsync(
                int executionId,
                int testCaseAssignmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionId",
                    executionId),

                new SqlParameter(
                    "@TestCaseAssignmentId",
                    testCaseAssignmentId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.GetExecutionLogsById,
                parameters,
                MapLog);
        }

        public async Task<IEnumerable<TestCaseExecutionLog>>
            GetByExecutionAsync(
                int executionId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionId",
                    executionId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.GetExecutionLogsById,
                parameters,
                MapLog);
        }

        public async Task<IEnumerable<ReleaseExecutionLogDto>>
            GetByReleaseAsync(
                int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.GetReleaseExecutionLogs,
                parameters,
                MapReleaseLog);
        }

        private static TestCaseExecutionLog MapLog(
            SqlDataReader reader)
        {
            return new TestCaseExecutionLog
            {
                TestCaseExecutionLogId =
                    reader.GetInt64(
                        reader.GetOrdinal(
                            "TestCaseExecutionLogId")),

                ExecutionId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionId")),

                ExecutionTestCaseId =
                    reader.IsDBNull(
                        reader.GetOrdinal("ExecutionTestCaseId"))
                        ? null
                        : reader.GetInt32(
                            reader.GetOrdinal("ExecutionTestCaseId")),

                TestCaseAssignmentId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "TestCaseAssignmentId")),

                StepName =
                    reader.GetString(
                        reader.GetOrdinal(
                            "StepName")),

                LogMessage =
                    reader.GetString(
                        reader.GetOrdinal(
                            "LogMessage")),

                LogLevel =
                    Enum.Parse<TestCaseLogLevel>(
                        reader.GetString(
                            reader.GetOrdinal(
                                "LogLevel")),
                        true),

                ExecutionStatus =
                    Enum.Parse<ExecutionStatus>(
                        reader.GetString(
                            reader.GetOrdinal(
                                "ExecutionStatus")),
                        true),

                ScreenshotId =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "ScreenshotId"))
                        ? null
                        : reader.GetInt32(
                            reader.GetOrdinal(
                                "ScreenshotId")),

                ErrorStackTrace =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "ErrorStackTrace"))
                        ? null
                        : reader.GetString(
                            reader.GetOrdinal(
                                "ErrorStackTrace")),

                CreatedOn =
                    reader.GetDateTime(
                        reader.GetOrdinal(
                            "CreatedOn")),

                CreatedBy =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "CreatedBy"))
                        ? null
                        : reader.GetGuid(
                            reader.GetOrdinal(
                                "CreatedBy")),

                LastModifiedOn =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "LastModifiedOn"))
                        ? null
                        : reader.GetDateTime(
                            reader.GetOrdinal(
                                "LastModifiedOn")),

                LastModifiedBy =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "LastModifiedBy"))
                        ? null
                        : reader.GetGuid(
                            reader.GetOrdinal(
                                "LastModifiedBy"))
            };
        }

        private static ReleaseExecutionLogDto
            MapReleaseLog(
                SqlDataReader reader)
        {
            return new ReleaseExecutionLogDto
            {
                TestCaseExecutionLogId =
                    reader.GetInt64(
                        reader.GetOrdinal(
                            "TestCaseExecutionLogId")),

                ExecutionId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionId")),

                TestCaseAssignmentId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "TestCaseAssignmentId")),

                ReleaseName =
                    reader.GetString(
                        reader.GetOrdinal(
                            "ReleaseName")),

                StepName =
                    reader.GetString(
                        reader.GetOrdinal(
                            "StepName")),

                LogMessage =
                    reader.GetString(
                        reader.GetOrdinal(
                            "LogMessage")),

                LogLevel =
                    Enum.Parse<TestCaseLogLevel>(
                        reader.GetString(
                            reader.GetOrdinal(
                                "LogLevel")),
                        true),

                ExecutionStatus =
                    Enum.Parse<ExecutionStatus>(
                        reader.GetString(
                            reader.GetOrdinal(
                                "ExecutionStatus")),
                        true),

                ScreenshotId =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "ScreenshotId"))
                        ? null
                        : reader.GetInt32(
                            reader.GetOrdinal(
                                "ScreenshotId")),

                ErrorStackTrace =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "ErrorStackTrace"))
                        ? null
                        : reader.GetString(
                            reader.GetOrdinal(
                                "ErrorStackTrace")),

                CreatedOn =
                    reader.GetDateTime(
                        reader.GetOrdinal(
                            "CreatedOn")),

                TestCaseId =
                    reader.GetString(
                        reader.GetOrdinal(
                            "TestCaseId")),

                                TestCaseDescription =
                    reader.GetString(
                        reader.GetOrdinal(
                            "TestCaseDescription")),

                                CreatedBy =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "CreatedBy"))
                        ? null
                        : reader.GetGuid(
                            reader.GetOrdinal(
                                "CreatedBy")),

                                LastModifiedOn =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "LastModifiedOn"))
                        ? null
                        : reader.GetDateTime(
                            reader.GetOrdinal(
                                "LastModifiedOn")),

                                LastModifiedBy =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "LastModifiedBy"))
                        ? null
                        : reader.GetGuid(
                            reader.GetOrdinal(
                                "LastModifiedBy"))
            };
        }
    }
}
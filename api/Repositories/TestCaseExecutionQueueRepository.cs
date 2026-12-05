using System.Data;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class TestCaseExecutionQueueRepository : ITestCaseExecutionQueueRepository
    {
        private readonly SqlDataAccessHelper _sqlDataAccessHelper;

        public TestCaseExecutionQueueRepository(SqlDataAccessHelper sqlDataAccessHelper)
        {
            _sqlDataAccessHelper = sqlDataAccessHelper;
        }


        public async Task<(int Id, Guid QueueId)> SingleRunNowAsync(int assignmentId, int assignmentTestCaseId, string browser, int? loginUserId = null)
        {
            var parameters = new[]
            {
                new SqlParameter("@AssignmentId", assignmentId),
                new SqlParameter("@AssignmentTestCaseId", assignmentTestCaseId),
                new SqlParameter("@Browser", browser),
                new SqlParameter("@LoginUserId", (object?)loginUserId ?? DBNull.Value)
            };

            var result = await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.SingleRunTestCaseNow, parameters,
                reader => new
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    QueueId = reader.GetGuid(reader.GetOrdinal("QueueId"))
                });

            var row = result.FirstOrDefault();
            if (row == null)
                throw new Exception("RunNow SP returned no data.");

            return (row.Id, row.QueueId);
        }

        public async Task<bool> BulkRunNowAsync(int assignmentId, List<int> assignmentTestCaseIds, string browser, int? loginUserId = null)
        {
            var table = new DataTable();
            table.Columns.Add("AssignmentTestCaseId", typeof(int));

            assignmentTestCaseIds.ForEach(id => table.Rows.Add(id));

            var parameters = new[]
            {
                new SqlParameter("@AssignmentId", assignmentId),
                new SqlParameter("@AssignmentTestCaseIds", table)
                {
                    SqlDbType = SqlDbType.Structured,
                    TypeName = "aut.AssignmentTestCaseIdList"
                },
                new SqlParameter("@Browser", browser),
                new SqlParameter("@LoginUserId", (object?)loginUserId ?? DBNull.Value)
            };

            var result = await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.BulkRunTestCasesNow, parameters);

            return result == 1;
        }

        public async Task<(int Id, Guid QueueId)> SingleScheduleAsync(int assignmentId, int assignmentTestCaseId, DateTime scheduleDate, string browser, int? loginUserId = null)
        {
            var parameters = new[]
            {
                new SqlParameter("@AssignmentId", assignmentId),
                new SqlParameter("@AssignmentTestCaseId", assignmentTestCaseId),
                new SqlParameter("@ScheduleDate", scheduleDate),
                new SqlParameter("@Browser", browser),
                new SqlParameter("@LoginUserId", (object?)loginUserId ?? DBNull.Value)
            };

            var result = await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.ScheduleSingleTestCase, parameters,
                reader => new
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    QueueId = reader.GetGuid(reader.GetOrdinal("QueueId"))
                });

            var row = result.FirstOrDefault();
            if (row == null)
                throw new Exception("ScheduleSingle SP returned no data.");

            return (row.Id, row.QueueId);
        }

        public async Task<bool> BulkScheduleAsync(int assignmentId, List<int> assignmentTestCaseIds, DateTime scheduleDate, string browser, int? loginUserId = null)
        {
            var table = new DataTable();
            table.Columns.Add("AssignmentTestCaseId", typeof(int));
            assignmentTestCaseIds.ForEach(id => table.Rows.Add(id));

            var parameters = new[]
            {
            new SqlParameter("@AssignmentId", assignmentId),
            new SqlParameter("@Browser", browser),
            new SqlParameter("@AssignmentTestCaseIds", table)
            {
                SqlDbType = SqlDbType.Structured,
                TypeName = "aut.AssignmentTestCaseIdList"
            },
            new SqlParameter("@ScheduleDate", scheduleDate),
            new SqlParameter("@LoginUserId", (object?)loginUserId ?? DBNull.Value)
        };

            var result = await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.BulkScheduleTestCases, parameters);

            return result == 1;
        }

        public async Task<IEnumerable<PendingExecutionQueue>> GetPendingExecutionQueuesAsync()
        {
            return await _sqlDataAccessHelper.ExecuteReaderAsync(SqlDbConstants.GetPendingExecutionQueues, [],
                reader => new PendingExecutionQueue
                {
                    QueueId = reader.GetGuid("QueueId"),
                    AssignmentId = reader.GetInt32("AssignmentId"),
                    AssignmentTestCaseId = reader.GetInt32("AssignmentTestCaseId"),
                    TestCaseId = reader.GetNullableString("TestCaseId"),
                    ReleaseId = reader.GetNullableInt("ReleaseId"),
                    EnvironmentId = reader.GetNullableInt("EnvironmentId"),
                    LibraryName = reader.GetNullableString("LibraryName"),
                    ClassName = reader.GetNullableString("ClassName"),
                    MethodName = reader.GetNullableString("MethodName"),
                    Environment = reader.GetNullableString("Environment"),
                    Browser = reader.GetNullableString("Browser"),
                    AssignedUser = reader.GetNullableInt("AssignedUser"),
                    LoginUserId = reader.GetNullableInt("LoginUserId"),
                    LoginUserName = reader.GetNullableString("LoginUserName"),
                    QueueStatus = reader.GetNullableString("QueueStatus"),
                    ExecutionDateTime = reader.GetNullableDateTime("ExecutionDateTime")
                }
            );
        }

        public async Task<int> UpdateQueueStatusAsync(Guid queueId, string status)
        {
            var parameters = new[]
            {
                new SqlParameter("@QueueId", SqlDbType.UniqueIdentifier, 150) { Value = queueId },
                new SqlParameter("@QueueStatus", SqlDbType.NVarChar, 150) { Value = status }
            };

            return await _sqlDataAccessHelper.ExecuteNonQueryAsync(SqlDbConstants.UpdateQueueStatus, parameters);
        }

        public async Task<IEnumerable<ReleaseDropdownModel>> GetAssignedReleasesForUserAsync(Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserId", userId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetAssignedReleasesForUser,
                parameters,
                reader => new ReleaseDropdownModel
                {
                    ReleaseId = reader.GetInt32("ReleaseId"),
                    ReleaseName = reader.GetNullableString("ReleaseName") ?? string.Empty,
                    Version = reader.GetNullableString("Version") ?? string.Empty,
                    ReleaseLifecycle = reader.GetNullableString("ReleaseLifecycle") ?? string.Empty,
                    EnvironmentId = reader.GetNullableInt("EnvironmentId")
                });
        }

        public async Task<IEnumerable<AssignmentDropdownModel>>
            GetAssignmentsForUserAsync(
                Guid userId,
                int releaseId)
                {
            var parameters = new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@ReleaseId", releaseId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetAssignmentsForUser,
                parameters,
                reader => new AssignmentDropdownModel
                {
                    AssignmentId = reader.GetInt32("AssignmentId"),
                    AssignmentName = reader.GetNullableString("AssignmentName") ?? string.Empty,
                    ReleaseId = reader.GetInt32("ReleaseId"),
                    ReleaseName = reader.GetNullableString("ReleaseName") ?? string.Empty,
                    Version = reader.GetNullableString("Version") ?? string.Empty,
                    ReleaseLifecycle = reader.GetNullableString("ReleaseLifecycle") ?? string.Empty,
                    EnvironmentId = reader.GetNullableInt("EnvironmentId"),
                    Environment = reader.GetNullableString("Environment") ?? string.Empty,
                    AssignedUserId = reader.GetInt32("AssignedUserId")
                });
        }

        public async Task<ReleaseExecutionSummaryModel>
            GetReleaseExecutionSummaryAsync(
                int releaseId,
                Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@ReleaseId", releaseId),
                new SqlParameter("@UserId", userId)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.GetReleaseExecutionSummary,
                    parameters,
                    reader => new ReleaseExecutionSummaryModel
                    {
                        TotalAssigned =
                            reader.GetInt32(
                                reader.GetOrdinal("TotalAssigned")),

                        PendingExecution =
                            reader.GetInt32(
                                reader.GetOrdinal("PendingExecution")),

                        Completed =
                            reader.GetInt32(
                                reader.GetOrdinal("Completed"))
                    });

            return result.FirstOrDefault()
                ?? new ReleaseExecutionSummaryModel();
        }

        public async Task<IEnumerable<AssignedTestCaseModel>>
            GetReleaseTestCasesAsync(
                int releaseId,
                Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@ReleaseId", releaseId),
                new SqlParameter("@UserId", userId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetReleaseTestCases,
                parameters,
                reader => new AssignedTestCaseModel
                {
                    TestCaseAssignmentId =
                        reader.GetInt32("TestCaseAssignmentId"),

                    TestCaseId =
                        reader.GetInt32("TestCaseId"),

                    MethodName =
                        reader.GetNullableString("MethodName"),

                    TestCaseDescription =
                        reader.GetNullableString("TestCaseDescription"),

                    Environment =
                        reader.GetNullableString("Environment"),

                    Priority =
                        reader.GetNullableString("Priority"),

                    TestCaseStatus =
                        reader.GetNullableString("TestCaseStatus"),

                    HasLogs =
                        reader.GetBoolean("HasLogs"),

                    HasScreenshots =
                        reader.GetBoolean("HasScreenshots")
                });
        }

        public async Task<IEnumerable<ExecutionEnvironmentModel>>
            GetMyEnvironmentsAsync(Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserId", userId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetMyEnvironments,
                parameters,
                reader => new ExecutionEnvironmentModel
                {
                    EnvironmentId =
                        reader.GetInt32("EnvironmentId"),

                    EnvironmentName =
                        reader.GetNullableString("EnvironmentName")
                            ?? string.Empty
                });
        }

        public async Task<IEnumerable<MyReleaseModel>>
            GetReleasesByEnvironmentAsync(
                int environmentId,
                Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter("@EnvironmentId", environmentId),
                new SqlParameter("@UserId", userId)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.TCEGetReleasesByEnvironment,
                parameters,
                reader => new MyReleaseModel
                {
                    ReleaseId =
                        reader.GetInt32("ReleaseId"),

                    ReleaseName =
                        reader.GetNullableString("ReleaseName")
                            ?? string.Empty,

                    Version =
                        reader.GetNullableString("Version")
                            ?? string.Empty,

                    ReleaseLifecycle =
                        reader.GetNullableString("ReleaseLifecycle")
                            ?? string.Empty,

                    EnvironmentId =
                        reader.GetNullableInt("EnvironmentId")
                });
        }

        public async Task<TestCaseExecutionHistoryPageDto?> GetExecutionHistoryPageAsync(
            int testCaseAssignmentId,
            Guid userId,
            bool canViewAll)
        {
                var parameters = new[]
                {
                    new SqlParameter(
                        "@TestCaseAssignmentId",
                        SqlDbType.Int)
                    {
                        Value = testCaseAssignmentId
                    },

                    new SqlParameter(
                        "@UserId",
                        SqlDbType.UniqueIdentifier)
                    {
                        Value = userId
                    },

                    new SqlParameter(
                        "@CanViewAll",
                        SqlDbType.Bit)
                    {
                        Value = canViewAll
                    }
                };

            ExecutionHistoryAssignmentDto? assignment = null;

            var stats = new ExecutionHistoryStatsDto();

            var executions =
                new List<TestCaseExecutionHistoryItemDto>();

            await _sqlDataAccessHelper.ExecuteMultipleReaderAsync(
                SqlDbConstants.GetTestCaseExecutionHistory,
                parameters,
                async reader =>
                {
                    /*
                     * Result set 1:
                     * Assignment summary
                     */
                    if (await reader.ReadAsync())
                    {
                        assignment =
                            new ExecutionHistoryAssignmentDto
                            {
                                TestCaseAssignmentId =
                                    reader.GetInt32(
                                        "TestCaseAssignmentId"),

                                TestCaseId =
                                    reader.GetInt32(
                                        "TestCaseId"),

                                TestCaseName =
                                    reader.GetNullableString(
                                        "TestCaseName")
                                    ?? string.Empty,

                                TestCaseDescription =
                                    reader.GetNullableString(
                                        "TestCaseDescription"),

                                EnvironmentId =
                                    reader.GetInt32(
                                        "EnvironmentId"),

                                EnvironmentName =
                                    reader.GetNullableString(
                                        "EnvironmentName")
                                    ?? string.Empty,

                                ReleaseId =
                                    reader.GetInt32(
                                        "ReleaseId"),

                                ReleaseName =
                                    reader.GetNullableString(
                                        "ReleaseName")
                                    ?? string.Empty,

                                ReleaseVersion =
                                    reader.GetNullableString(
                                        "ReleaseVersion")
                            };
                    }

                    /*
                     * Result set 2:
                     * Execution statistics
                     */
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            stats =
                                new ExecutionHistoryStatsDto
                                {
                                    TotalRuns =
                                        reader.GetNullableInt(
                                            "TotalRuns")
                                        ?? 0,

                                    Passed =
                                        reader.GetNullableInt(
                                            "Passed")
                                        ?? 0,

                                    Failed =
                                        reader.GetNullableInt(
                                            "Failed")
                                        ?? 0,

                                    Running =
                                        reader.GetNullableInt(
                                            "Running")
                                        ?? 0
                                };
                        }
                    }

                    /*
                     * Result set 3:
                     * Execution history rows
                     */
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            executions.Add(
                                new TestCaseExecutionHistoryItemDto
                                {
                                    ExecutionId =
                                        reader.GetInt32(
                                            "ExecutionId"),

                                    ExecutionDisplayId =
                                        reader.GetNullableString(
                                            "ExecutionDisplayId")
                                        ?? string.Empty,

                                    TestCaseAssignmentId =
                                        reader.GetInt32(
                                            "TestCaseAssignmentId"),

                                    StartedAt =
                                        reader.GetNullableDateTime(
                                            "StartedAt"),

                                    CompletedAt =
                                        reader.GetNullableDateTime(
                                            "CompletedAt"),

                                    Browser =
                                        reader.GetNullableString(
                                            "Browser"),

                                    Trigger =
                                        reader.GetNullableString(
                                            "Trigger")
                                        ?? string.Empty,

                                    ExecutedBy =
                                        reader.GetNullableString(
                                            "ExecutedBy")
                                        ?? string.Empty,

                                    DurationSeconds =
                                        reader.GetNullableDecimal(
                                            "DurationSeconds"),

                                    DurationDisplay =
                                        reader.GetNullableString(
                                            "DurationDisplay")
                                        ?? string.Empty,

                                    ExecutionStatus =
                                        reader.GetNullableString(
                                            "ExecutionStatus")
                                        ?? string.Empty,

                                    HasLogs =
                                        reader.GetBoolean(
                                            "HasLogs"),

                                    HasScreenshots =
                                        reader.GetBoolean(
                                            "HasScreenshots"),

                                    ScreenshotCount =
                                        reader.GetNullableInt(
                                            "ScreenshotCount")
                                        ?? 0
                                });
                        }
                    }
                });

            /*
             * No assignment row means the assignment either:
             *   - does not exist,
             *   - is inactive, or
             *   - does not belong to this user.
             *
             * Returning null allows the controller to return 404.
             */
            if (assignment is null)
            {
                return null;
            }

            return new TestCaseExecutionHistoryPageDto
            {
                Assignment = assignment,
                Stats = stats,
                Executions = executions
            };
        }



        public async Task<TestCaseExecutionDetailsDto?> GetExecutionHistoryDetailsAsync(
            int executionId,
            Guid userId,
            bool canViewAll)
        {
                var parameters = new[]
                {
                    new SqlParameter(
                        "@ExecutionId",
                        SqlDbType.Int)
                    {
                        Value = executionId
                    },

                    new SqlParameter(
                        "@UserId",
                        SqlDbType.UniqueIdentifier)
                    {
                        Value = userId
                    },

                    new SqlParameter(
                        "@CanViewAll",
                        SqlDbType.Bit)
                    {
                        Value = canViewAll
                    }
                };

            TestCaseExecutionDetailsDto? details = null;

            var stepLogs =
                new List<ExecutionHistoryStepLogDto>();

            var screenshots =
                new List<ExecutionHistoryScreenshotDto>();

            await _sqlDataAccessHelper.ExecuteMultipleReaderAsync(
                SqlDbConstants.GetTestCaseExecutionHistoryDetails,
                parameters,
                async reader =>
                {
                    /*
                     * Result set 1:
                     * Execution run information
                     */
                    if (await reader.ReadAsync())
                    {
                        details =
                            new TestCaseExecutionDetailsDto
                            {
                                ExecutionId =
                                    reader.GetInt32(
                                        "ExecutionId"),

                                ExecutionDisplayId =
                                    reader.GetNullableString(
                                        "ExecutionDisplayId")
                                    ?? string.Empty,

                                ExecutionStatus =
                                    reader.GetNullableString(
                                        "ExecutionStatus")
                                    ?? string.Empty,

                                StartedAt =
                                    reader.GetNullableDateTime(
                                        "StartedAt"),

                                CompletedAt =
                                    reader.GetNullableDateTime(
                                        "CompletedAt"),

                                Browser =
                                    reader.GetNullableString(
                                        "Browser"),

                                Trigger =
                                    reader.GetNullableString(
                                        "Trigger")
                                    ?? string.Empty,

                                ExecutedBy =
                                    reader.GetNullableString(
                                        "ExecutedBy")
                                    ?? string.Empty,

                                DurationSeconds =
                                    reader.GetNullableDecimal(
                                        "DurationSeconds"),

                                DurationDisplay =
                                    reader.GetNullableString(
                                        "DurationDisplay")
                                    ?? string.Empty,

                                ErrorMessage =
                                    reader.GetNullableString(
                                        "ErrorMessage")
                            };
                    }

                    /*
                     * Result set 2:
                     * Execution step logs
                     */
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            stepLogs.Add(
                                new ExecutionHistoryStepLogDto
                                {
                                    TestCaseExecutionLogId =
                                        reader.GetInt64(
                                            reader.GetOrdinal(
                                                "TestCaseExecutionLogId")),

                                    ExecutionId =
                                        reader.GetInt32(
                                            "ExecutionId"),

                                    StepNumber =
                                        reader.GetNullableInt(
                                            "StepNumber"),

                                    Description =
                                        reader.GetNullableString(
                                            "Description")
                                        ?? string.Empty,

                                    LogLevel =
                                        reader.GetNullableString(
                                            "LogLevel"),

                                    ExecutionStatus =
                                        reader.GetNullableString(
                                            "ExecutionStatus"),

                                    StartedAt =
                                        reader.GetNullableDateTime(
                                            "StartedAt"),

                                    CompletedAt =
                                        reader.GetNullableDateTime(
                                            "CompletedAt"),

                                    DurationSeconds =
                                        reader.GetNullableDecimal(
                                            "DurationSeconds"),

                                    DurationDisplay =
                                        reader.GetNullableString(
                                            "DurationDisplay"),

                                    ErrorMessage =
                                        reader.GetNullableString(
                                            "ErrorMessage"),

                                    HasScreenshot =
                                        reader.GetBoolean(
                                            "HasScreenshot"),

                                    ScreenshotId =
                                        reader.GetNullableInt(
                                            "ScreenshotId")
                                });
                        }
                    }

                    /*
                     * Result set 3:
                     * Execution screenshots
                     */
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            screenshots.Add(
                                new ExecutionHistoryScreenshotDto
                                {
                                    ExecutionScreenshotId =
                                        reader.GetInt32(
                                            "ExecutionScreenshotId"),

                                    ExecutionId =
                                        reader.GetInt32(
                                            "ExecutionId"),

                                    TestCaseExecutionLogId =
                                        reader.GetNullableInt64(
                                            "TestCaseExecutionLogId"),

                                    FileName =
                                        reader.GetNullableString(
                                            "FileName")
                                        ?? string.Empty,

                                    ContentType =
                                        reader.GetNullableString(
                                            "ContentType")
                                        ?? string.Empty,

                                    CapturedAt =
                                        reader.GetNullableDateTime(
                                            "CapturedAt"),

                                    StepDescription =
                                        reader.GetNullableString(
                                            "StepDescription"),

                                    DownloadUrl =
                                        reader.GetNullableString(
                                            "DownloadUrl")
                                });
                        }
                    }
                });

            /*
             * A missing first result-set row means the execution:
             *   - does not exist,
             *   - is not a TestCase execution,
             *   - belongs to another assignment/user, or
             *   - is associated with an inactive assignment.
             */
            if (details is null)
            {
                return null;
            }

            details.StepLogs = stepLogs;
            details.Screenshots = screenshots;

            return details;
        }

        public async Task<ExecutionHistoryScreenshotContentDto?>
    GetExecutionHistoryScreenshotContentAsync(
        int executionScreenshotId,
        Guid userId,
        bool canViewAll)
        {
            var parameters = new[]
            {
        new SqlParameter(
            "@ExecutionScreenshotId",
            SqlDbType.Int)
        {
            Value = executionScreenshotId
        },

        new SqlParameter(
            "@UserId",
            SqlDbType.UniqueIdentifier)
        {
            Value = userId
        },

        new SqlParameter(
            "@CanViewAll",
            SqlDbType.Bit)
        {
            Value = canViewAll
        }
    };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.GetExecutionHistoryScreenshotContent,
                    parameters,
                    reader =>
                        new ExecutionHistoryScreenshotContentDto
                        {
                            ExecutionScreenshotId =
                                reader.GetInt32(
                                    "ExecutionScreenshotId"),

                            ExecutionId =
                                reader.GetInt32(
                                    "ExecutionId"),

                            TestCaseAssignmentId =
                                reader.GetInt32(
                                    "TestCaseAssignmentId"),

                            DocumentId =
                                reader.GetInt32(
                                    "DocumentId"),

                            OriginalFileName =
                                reader.GetNullableString(
                                    "OriginalFileName")
                                ?? string.Empty,

                            StoragePath =
                                reader.GetNullableString(
                                    "StoragePath")
                                ?? string.Empty,

                            BucketName =
                                reader.GetNullableString(
                                    "BucketName")
                                ?? string.Empty,

                            VersionId =
                                reader.GetNullableString(
                                    "VersionId"),

                            ContentType =
                                reader.GetNullableString(
                                    "ContentType")
                        });

            return result.FirstOrDefault();
        }


    }

}

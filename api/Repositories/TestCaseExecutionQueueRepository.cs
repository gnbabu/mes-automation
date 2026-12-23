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

        public async Task<IEnumerable<ReleaseDropdownModel>> GetAssignedReleasesForUserAsync(
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@CanViewAll", canViewAll)
            };

            return await _sqlDataAccessHelper.ExecuteReaderAsync(
                SqlDbConstants.GetAssignedReleasesForUser,
                parameters,
                reader => new ReleaseDropdownModel
                {
                    ReleaseId = reader.GetInt32("ReleaseId"),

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

        public async Task<PagedResult<AssignedTestCaseModel>> GetReleaseTestCasesAsync(
            int releaseId,
            Guid userId,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection)
        {
            var parameters = new[]
            {
                new SqlParameter("@ReleaseId", releaseId),
                new SqlParameter("@UserId", userId),
                new SqlParameter("@PageNumber", pageNumber),
                new SqlParameter("@PageSize", pageSize),
                new SqlParameter("@SortField", sortField),
                new SqlParameter("@SortDirection", sortDirection)
            };

            var result = new PagedResult<AssignedTestCaseModel>
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            await _sqlDataAccessHelper.ExecuteMultipleReaderAsync(
                SqlDbConstants.GetReleaseTestCases,
                parameters,
                async reader =>
                {
                    // Result Set 1: Test Cases
                    while (await reader.ReadAsync())
                    {
                        result.Data.Add(new AssignedTestCaseModel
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

                    // Result Set 2: Total Records
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            result.TotalRecords =
                                reader.GetInt32("TotalRecords");
                        }
                    }
                });

            return result;
        }

        public async Task<IEnumerable<ExecutionEnvironmentModel>> GetMyEnvironmentsAsync(
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@CanViewAll", canViewAll)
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

        public async Task<IEnumerable<MyReleaseModel>> GetReleasesByEnvironmentAsync(
            int environmentId,
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    environmentId),

                new SqlParameter(
                    "@UserId",
                    userId),

                new SqlParameter(
                    "@CanViewAll",
                    canViewAll)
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
            bool canViewAll,
            int? executionTestCaseId = null)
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
                    },

                    new SqlParameter(
                        "@ExecutionTestCaseId",
                        SqlDbType.Int)
                    {
                        Value = executionTestCaseId.HasValue
                            ? executionTestCaseId.Value
                            : DBNull.Value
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

        public async Task<ExecutionHistoryScreenshotContentDto?> GetExecutionHistoryScreenshotContentAsync(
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

                            StorageProvider =
                                reader.GetNullableString(
                                    "StorageProvider")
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

        public async Task<PagedResult<ReleaseExecutionGridModel>> GetReleaseExecutionGridAsync(
            int environmentId,
            Guid userId,
            bool canViewAll,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection)
        {
            var parameters = new[]
            {
                new SqlParameter("@EnvironmentId", environmentId),
                new SqlParameter("@UserId", userId),
                new SqlParameter("@CanViewAll", canViewAll),
                new SqlParameter("@PageNumber", pageNumber),
                new SqlParameter("@PageSize", pageSize),
                new SqlParameter("@SortField", sortField),
                new SqlParameter("@SortDirection", sortDirection)
            };

            var result = new PagedResult<ReleaseExecutionGridModel>
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            await _sqlDataAccessHelper.ExecuteMultipleReaderAsync(
                SqlDbConstants.GetReleaseExecutionGrid,
                parameters,
                async reader =>
                {
                    // Result Set 1: Releases
                    while (await reader.ReadAsync())
                    {
                        result.Data.Add(new ReleaseExecutionGridModel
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
                                reader.GetInt32("EnvironmentId"),

                            TestSuiteCount =
                                reader.GetInt32("TestSuiteCount"),

                            TestCaseCount =
                                reader.GetInt32("TestCaseCount"),

                            AssignedToMeCount =
                                reader.GetInt32("AssignedToMeCount")
                        });
                    }

                    // Result Set 2: Total Records
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            result.TotalRecords =
                                reader.GetInt32("TotalRecords");
                        }
                    }
                });

            return result;
        }

        public async Task<ReleaseExecutionInfoModel?> GetReleaseForExecutionAsync(
            int releaseId,
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter("@ReleaseId", releaseId),

                new SqlParameter("@UserId", userId),

                new SqlParameter("@CanViewAll", canViewAll)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.GetReleaseForExecution,
                    parameters,
                    reader => new ReleaseExecutionInfoModel
                    {
                        ReleaseId =
                            reader.GetInt32("ReleaseId"),

                        EnvironmentId =
                            reader.GetInt32("EnvironmentId"),

                        ReleaseLifecycle =
                            reader.GetNullableString(
                                "ReleaseLifecycle")
                            ?? string.Empty
                    });

            return result.FirstOrDefault();
        }

        public async Task<ExecutionHistoryByTypePageDto?> GetExecutionHistoryByTypeAsync(
            int executionTypeId,
            int entityId,
            Guid userId,
            bool canViewAll,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection,
            string? status,
            string? browser,
            string dateRange,
            string? searchText)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionTypeId", executionTypeId),

                new SqlParameter(
                    "@EntityId", entityId),

                new SqlParameter(
                    "@UserId", userId),

                new SqlParameter(
                    "@CanViewAll", canViewAll),

                new SqlParameter(
                    "@PageNumber", pageNumber),

                new SqlParameter(
                    "@PageSize", pageSize),

                new SqlParameter(
                    "@SortField", sortField),

                new SqlParameter(
                    "@SortDirection", sortDirection),

                new SqlParameter(
                    "@Status",
                    (object?)status ?? DBNull.Value),

                new SqlParameter(
                    "@Browser",
                    (object?)browser ?? DBNull.Value),

                new SqlParameter(
                    "@DateRange", dateRange),

                new SqlParameter(
                    "@SearchText",
                    (object?)searchText ?? DBNull.Value)
            };

            ExecutionHistoryEntityDto? entity = null;

            var stats = new ExecutionHistoryStatsDto();

            var executions =
                new List<TestCaseExecutionHistoryItemDto>();

            var totalRecords = 0;

            await _sqlDataAccessHelper.ExecuteMultipleReaderAsync(
                SqlDbConstants.GetExecutionHistoryByType,
                parameters,
                async reader =>
                {
                    /*
                     * Result Set 1:
                     * Entity Information
                     */
                    if (await reader.ReadAsync())
                    {
                        entity = new ExecutionHistoryEntityDto
                        {
                            ExecutionTypeId =
                                reader.GetInt32(
                                    "ExecutionTypeId"),

                            EntityId =
                                reader.GetInt32(
                                    "EntityId"),

                            EntityName =
                                reader.GetNullableString(
                                    "EntityName")
                                ?? string.Empty,

                            EntityVersion =
                                reader.GetNullableString(
                                    "EntityVersion")
                                ?? string.Empty,

                            EnvironmentId =
                                reader.GetNullableInt(
                                    "EnvironmentId"),

                            TestCaseId =
                                reader.GetNullableInt(
                                    "TestCaseId"),

                            TestCaseDescription =
                                reader.GetNullableString(
                                    "TestCaseDescription"),

                            ReleaseId =
                                reader.GetNullableInt(
                                    "ReleaseId"),

                            ReleaseName =
                                reader.GetNullableString(
                                    "ReleaseName"),

                            EnvironmentName =
                                reader.GetNullableString(
                                    "EnvironmentName")
                        };
                    }

                    /*
                     * Result Set 2:
                     * Execution Statistics
                     */
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            stats = new ExecutionHistoryStatsDto
                            {
                                TotalRuns =
                                    reader.GetInt32(
                                        "TotalRuns"),

                                Passed =
                                    reader.GetInt32(
                                        "Passed"),

                                Failed =
                                    reader.GetInt32(
                                        "Failed"),

                                Running =
                                    reader.GetInt32(
                                        "Running")
                            };
                        }
                    }

                    /*
                     * Result Set 3:
                     * Paginated Execution History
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

                                    EnvironmentName =
                                        reader.GetNullableString("EnvironmentName"),

                                    ScreenshotCount =
                                        reader.GetInt32(
                                            "ScreenshotCount")
                                });
                        }
                    }

                    /*
                     * Result Set 4:
                     * Total Matching Records
                     */
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            totalRecords =
                                reader.GetInt32(
                                    "TotalRecords");
                        }
                    }
                });

            /*
             * No entity means the requested entity
             * does not exist or is not accessible.
             */
            if (entity == null)
            {
                return null;
            }

            return new ExecutionHistoryByTypePageDto
            {
                Entity = entity,
                Stats = stats,
                Executions = executions,
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        public async Task<PagedResult<TestSuiteExecutionGridModel>> GetTestSuiteExecutionGridAsync(
            int environmentId,
            Guid userId,
            bool canViewAll,
            int pageNumber,
            int pageSize,
            string sortField,
            string sortDirection)
        {
            var parameters = new[]
            {
                new SqlParameter("@EnvironmentId", environmentId),
                new SqlParameter("@UserId", userId),
                new SqlParameter("@CanViewAll", canViewAll),
                new SqlParameter("@PageNumber", pageNumber),
                new SqlParameter("@PageSize", pageSize),
                new SqlParameter("@SortField", sortField),
                new SqlParameter("@SortDirection", sortDirection)
            };

            var result = new PagedResult<TestSuiteExecutionGridModel>
            {
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            await _sqlDataAccessHelper.ExecuteMultipleReaderAsync(
                SqlDbConstants.GetTestSuiteExecutionGrid,
                parameters,
                async reader =>
                {
                    // Result Set 1: Test Suites
                    while (await reader.ReadAsync())
                    {
                        result.Data.Add(new TestSuiteExecutionGridModel
                        {
                            TestSuiteId =
                                reader.GetInt32("TestSuiteId"),

                            TestSuiteName =
                                reader.GetNullableString("TestSuiteName")
                                ?? string.Empty,

                            Version =
                                reader.GetNullableString("Version")
                                ?? string.Empty,

                            ReleaseId =
                                reader.GetInt32("ReleaseId"),

                            ReleaseName =
                                reader.GetNullableString("ReleaseName")
                                ?? string.Empty,

                            ReleaseVersion =
                                reader.GetNullableString("ReleaseVersion")
                                ?? string.Empty,

                            ReleaseLifecycle =
                                reader.GetNullableString("ReleaseLifecycle")
                                ?? string.Empty,

                            EnvironmentId =
                                reader.GetInt32("EnvironmentId"),

                            TestCaseCount =
                                reader.GetInt32("TestCaseCount"),

                            AssignedToMeCount =
                                reader.GetInt32("AssignedToMeCount")
                        });
                    }

                    // Result Set 2: Total Records
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            result.TotalRecords =
                                reader.GetInt32("TotalRecords");
                        }
                    }
                });

            return result;
        }

        public async Task<TestSuiteExecutionInfoModel?> GetTestSuiteForExecutionAsync(
            int testSuiteId,
            int releaseId,
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    SqlDbType.Int)
                {
                    Value = testSuiteId
                },

                new SqlParameter(
                    "@ReleaseId",
                    SqlDbType.Int)
                {
                    Value = releaseId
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
                    SqlDbConstants.GetTestSuiteForExecution,
                    parameters,
                    reader => new TestSuiteExecutionInfoModel
                    {
                        TestSuiteId =
                            reader.GetInt32("TestSuiteId"),

                        ReleaseId =
                            reader.GetInt32("ReleaseId"),

                        EnvironmentId =
                            reader.GetInt32("EnvironmentId"),

                        ReleaseLifecycle =
                            reader.GetNullableString(
                                "ReleaseLifecycle")
                            ?? string.Empty
                    });

            return result.FirstOrDefault();
        }

        public async Task<ExecutionDashboardStatsModel> GetExecutionDashboardStatsAsync(
            int environmentId,
            int executionTypeId,
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                },

                new SqlParameter(
                    "@ExecutionTypeId",
                    SqlDbType.Int)
                {
                    Value = executionTypeId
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
                    SqlDbConstants.GetExecutionDashboardStats,
                    parameters,
                    reader => new ExecutionDashboardStatsModel
                    {
                        Total = reader.GetInt32("Total"),

                        Pending = reader.GetInt32("Pending"),

                        Completed = reader.GetInt32("Completed")
                    });

            return result.FirstOrDefault()
                ?? new ExecutionDashboardStatsModel();
        }

        public async Task<ExecutionHistoryDetailsDto?> GetExecutionHistoryDetailsByTypeAsync(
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

            var result = new ExecutionHistoryDetailsDto();

            await _sqlDataAccessHelper.ExecuteMultipleReaderAsync(
                SqlDbConstants.GetExecutionHistoryDetailsByType,
                parameters,
                async reader =>
                {
                    /*
                     * Result Set 1:
                     * Root Execution Information
                     */
                    if (await reader.ReadAsync())
                    {
                        result.Execution = new ExecutionHistoryRunDto
                        {
                            ExecutionId =
                                reader.GetInt32("ExecutionId"),

                            ExecutionDisplayId =
                                reader.GetNullableString("ExecutionDisplayId")
                                ?? string.Empty,

                            ExecutionTypeId =
                                reader.GetInt32("ExecutionTypeId"),

                            ExecutionTypeName =
                                reader.GetNullableString("ExecutionTypeName")
                                ?? string.Empty,

                            EntityId =
                                reader.GetInt32("EntityId"),

                            ExecutionStatus =
                                reader.GetNullableString("ExecutionStatus")
                                ?? string.Empty,

                            Browser =
                                reader.GetNullableString("Browser"),

                            Trigger =
                                reader.GetNullableString("Trigger")
                                ?? string.Empty,

                            ExecutedBy =
                                reader.GetNullableString("ExecutedBy")
                                ?? string.Empty,

                            StartedAt =
                                reader.GetNullableDateTime("StartedAt"),

                            CompletedAt =
                                reader.GetNullableDateTime("CompletedAt"),

                            DurationSeconds =
                                reader.GetNullableDecimal("DurationSeconds"),

                            DurationDisplay =
                                reader.GetNullableString("DurationDisplay")
                                ?? string.Empty
                        };
                    }

                    /*
                     * Result Set 2:
                     * Executed Test Suites
                     */
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.TestSuites.Add(
                                new ExecutionHistoryTestSuiteDto
                                {
                                    ExecutionTestSuiteId =
                                        reader.GetInt32("ExecutionTestSuiteId"),

                                    ExecutionId =
                                        reader.GetInt32("ExecutionId"),

                                    TestSuiteId =
                                        reader.GetInt32("TestSuiteId"),

                                    TestSuiteName =
                                        reader.GetNullableString("TestSuiteName")
                                        ?? string.Empty,

                                    Version =
                                        reader.GetNullableString("Version")
                                        ?? string.Empty,

                                    TestCaseCount =
                                        reader.GetInt32("TestCaseCount"),

                                    PassedCount =
                                        reader.GetInt32("PassedCount"),

                                    FailedCount =
                                        reader.GetInt32("FailedCount")
                                });
                        }
                    }

                    /*
                     * Result Set 3:
                     * Executed Test Cases
                     */
                    if (await reader.NextResultAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.TestCases.Add(
                                new ExecutionHistoryTestCaseDto
                                {
                                    ExecutionTestCaseId =
                                        reader.GetInt32("ExecutionTestCaseId"),

                                    ExecutionId =
                                        reader.GetInt32("ExecutionId"),

                                    ExecutionTestSuiteId =
                                        reader.GetNullableInt("ExecutionTestSuiteId"),

                                    TestCaseAssignmentId =
                                        reader.GetInt32("TestCaseAssignmentId"),

                                    TestCaseId =
                                        reader.GetInt32("TestCaseId"),

                                    TestCaseName =
                                        reader.GetNullableString("TestCaseName")
                                        ?? string.Empty,

                                    TestCaseDescription =
                                        reader.GetNullableString("TestCaseDescription"),

                                    ReleaseWorkflowStepId =
                                        reader.GetNullableInt("ReleaseWorkflowStepId"),

                                    WorkflowStepName =
                                        reader.GetNullableString("WorkflowStepName"),

                                    WorkflowStepOrder =
                                        reader.GetNullableInt("WorkflowStepOrder"),

                                    ExecutionStatusId =
                                        reader.GetNullableInt("ExecutionStatusId"),

                                    ExecutionStatus =
                                        reader.GetNullableString("ExecutionStatus")
                                        ?? string.Empty,

                                    StartedAt =
                                        reader.GetNullableDateTime("StartedAt"),

                                    CompletedAt =
                                        reader.GetNullableDateTime("CompletedAt"),

                                    DurationSeconds =
                                        reader.GetNullableDecimal("DurationSeconds"),

                                    ErrorMessage =
                                        reader.GetNullableString("ErrorMessage"),

                                    ExecutionResultId =
                                        reader.GetNullableInt("ExecutionResultId")
                                });
                        }
                    }
                });

            /*
             * No root execution row means the execution
             * does not exist or is not accessible.
             */
            if (result.Execution == null)
            {
                return null;
            }

            return result;
        }


    }

}

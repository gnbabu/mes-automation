using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;

using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace AutomationAPI.Repositories
{
    public class ReleaseManagementRepository
        : IReleaseManagementRepository
    {
        private readonly SqlDataAccessHelper _db;

        public ReleaseManagementRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        //
        // RELEASE TEST SUITES
        //

        public async Task<IEnumerable<TestSuiteModel>>
            GetReleaseTestSuitesAsync(
                int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseTestSuiteGet,
                parameters,
                reader => new TestSuiteModel
                {
                    TestSuiteId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestSuiteId")),

                    TestSuiteName =
                        reader.GetString(
                            reader.GetOrdinal("TestSuiteName")),

                    Version =
                        reader.GetString(
                            reader.GetOrdinal("Version")),

                    Status =
                        reader.GetNullableString(
                            "Status") ?? string.Empty,

                    TestCaseCount =
                        reader.GetNullableInt(
                            "TestCaseCount") ?? 0
                });
        }

        public async Task AddTestSuiteAsync(
            int releaseId,
            int testSuiteId,
            Guid addedBy)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@AddedBy",
                    (object?)addedBy ?? DBNull.Value)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseTestSuiteAdd,
                parameters);
        }

        public async Task RemoveTestSuiteAsync(
            int releaseId,
            int testSuiteId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseTestSuiteDelete,
                parameters);
        }

        //
        // RELEASE TEST CASES
        //

        public async Task AddTestCaseAsync(
            int releaseId,
            int testCaseId,
            Guid addedBy)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@TestCaseId",
                    testCaseId),

                new SqlParameter(
                    "@AddedBy",
                    (object?)addedBy ?? DBNull.Value)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseTestCaseAdd,
                parameters);
        }

        public async Task RemoveTestCaseAsync(
            int releaseId,
            int testCaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@TestCaseId",
                    testCaseId)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseTestCaseDelete,
                parameters);
        }

        //
        // BULK OPERATIONS
        //

        public async Task AddTestSuitesAsync(
            int releaseId,
            IEnumerable<int> testSuiteIds,
            Guid addedBy)
        {
            foreach (var testSuiteId in testSuiteIds)
            {
                await AddTestSuiteAsync(
                    releaseId,
                    testSuiteId,
                    addedBy);
            }
        }

        public async Task AddTestCasesAsync(
            int releaseId,
            IEnumerable<int> testCaseIds,
            Guid addedBy)
        {
            foreach (var testCaseId in testCaseIds)
            {
                await AddTestCaseAsync(
                    releaseId,
                    testCaseId,
                    addedBy);
            }
        }

        //
        // SUMMARY
        //

        public async Task<int>
            GetTestSuiteCountAsync(
                int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.ReleaseTestSuiteCount,
                parameters);
        }

        public async Task<int>
            GetTestCaseCountAsync(
                int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.ReleaseTestCaseCount,
                parameters);
        }

        public async Task<int>
            GetEstimatedDurationSecondsAsync(
                int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.ReleaseEstimatedDuration,
                parameters);
        }

        public async Task<IEnumerable<TestCaseTypeModel>>
            GetTestCaseTypesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseManagementTestCaseTypeGet,
                Array.Empty<SqlParameter>(),
                reader => new TestCaseTypeModel
                {
                    TestCaseTypeId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestCaseTypeId")),

                    TestCaseTypeName =
                        reader.GetString(
                            reader.GetOrdinal("TestCaseTypeName"))
                });
        }

        public async Task<IEnumerable<EnvironmentModel>>
            GetEnvironmentsAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseManagementEnvironmentGet,
                Array.Empty<SqlParameter>(),
                reader => new EnvironmentModel
                {
                    EnvironmentId =
                        reader.GetInt32(
                            reader.GetOrdinal("EnvironmentId")),

                    EnvironmentName =
                        reader.GetString(
                            reader.GetOrdinal("EnvironmentName")),

                    IsActive =
                        reader.GetBoolean(
                            reader.GetOrdinal("IsActive"))
                });
        }

        public async Task<IEnumerable<TestSuiteModel>>
            GetTestSuitesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseManagementTestSuiteGet,
                Array.Empty<SqlParameter>(),
                reader => new TestSuiteModel
                {
                    TestSuiteId =
                        reader.GetInt32(
                            reader.GetOrdinal("TestSuiteId")),

                    TestSuiteName =
                        reader.GetString(
                            reader.GetOrdinal("TestSuiteName")),

                    Version =
                        reader.GetString(
                            reader.GetOrdinal("Version")),

                    Status =
                        reader.GetNullableString(
                            "Status") ?? string.Empty,

                    TestCaseCount =
                        reader.GetNullableInt(
                            "TestCaseCount") ?? 0
                });
        }

        private static TestCaseModelNew MapTestCase(
            SqlDataReader reader)
        {
            return new TestCaseModelNew
            {
                TestCaseId =
                    reader.GetInt32(
                        reader.GetOrdinal("TestCaseId")),

                TestSuiteId =
                    reader.GetInt32(
                        reader.GetOrdinal("TestSuiteId")),

                TestCaseName =
                    reader.GetString(
                        reader.GetOrdinal("TestCaseName")),

                TestCaseDescription =
                    reader.GetNullableString(
                        "TestCaseDescription") ??
                    string.Empty,

                EntryMethod =
                    reader.GetNullableString(
                        "EntryMethod") ??
                    string.Empty,

                DisplayOrder =
                    reader.GetNullableInt(
                        "DisplayOrder") ?? 0,

                EstimatedDurationSeconds =
                    reader.GetNullableInt(
                        "EstimatedDurationSeconds") ?? 0,

                IsActive =
                    reader.GetBoolean(
                        reader.GetOrdinal("IsActive"))
            };
        }

        public async Task<IEnumerable<TestCaseModelNew>>
            GetTestCasesByTestSuiteAsync(
        int testSuiteId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseManagementTestCaseBySuiteGet,
                parameters,
                MapTestCase);
        }

        public async Task<IEnumerable<ReleaseModel>>
            GetReleasesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseManagementReleaseGetAll,
                Array.Empty<SqlParameter>(),
                MapRelease);
        }

        public async Task<ReleaseModel?>
            GetReleaseByIdAsync(
                int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            var releases =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants.ReleaseManagementReleaseGetById,
                    parameters,
                    MapRelease);

            var release = releases.FirstOrDefault();

            if (release == null)
            {
                return null;
            }

            release.Workflow = await GetWorkflowAsync(releaseId);

            release.WorkflowEnabled =
                release.Workflow?.IsEnabled ?? false;

            return release;
        }

        private static ReleaseModel MapRelease(
            SqlDataReader reader)
        {
            return new ReleaseModel
            {
                ReleaseId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ReleaseId")),

                ReleaseName =
                    reader.GetString(
                        reader.GetOrdinal(
                            "ReleaseName")),

                Version =
                    reader.GetString(
                        reader.GetOrdinal(
                            "Version")),

                EnvironmentId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "EnvironmentId")),

                EnvironmentName =
                    reader.GetNullableString(
                        "EnvironmentName") ??
                    string.Empty,

                Description =
                    reader.GetNullableString(
                        "Description") ??
                    string.Empty,

                ReleaseLifecycle =
                    reader.GetNullableString(
                        "ReleaseLifecycle") ??
                    string.Empty,

                SignOffStatus =
                    reader.GetNullableString(
                        "SignOffStatus") ??
                    "Pending",

                WorkflowEnabled =
                    reader.GetBoolean(
                        reader.GetOrdinal("WorkflowEnabled")),

                HeaderColorStart =
                    reader.GetNullableString(
                        "HeaderColorStart") ??
                    "#5c3c9e",

                HeaderColorEnd =
                    reader.GetNullableString(
                        "HeaderColorEnd") ??
                    "#7c4dff",

                IsActive =
                    reader.GetBoolean(
                        reader.GetOrdinal(
                            "IsActive")),

                IsDeleted =
                    reader.GetBoolean(
                        reader.GetOrdinal(
                            "IsDeleted")),

                TotalDiscoveredTests =
                    reader.GetNullableInt(
                        "TotalDiscoveredTests") ?? 0,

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

                FolderReady =
                    reader.GetBoolean(
                        reader.GetOrdinal(
                            "FolderReady")),

                CreatedBy =
                    reader.GetNullableString(
                        "CreatedBy") ??
                    string.Empty,

                CreatedOn =
                    reader.GetNullableDateTime(
                        "CreatedOn"),

                ActivatedBy =
                    reader.GetNullableString(
                        "ActivatedBy") ??
                    string.Empty,

                ActivatedOn =
                    reader.GetNullableDateTime(
                        "ActivatedOn"),

                ModifiedBy =
                    reader.GetNullableString(
                        "ModifiedBy") ??
                    string.Empty,

                ModifiedOn =
                    reader.GetNullableDateTime(
                        "ModifiedOn")
            };
        }

        public async Task<IEnumerable<TestCaseModelNew>>
            GetTestCasesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseManagementTestCaseGet,
                Array.Empty<SqlParameter>(),
                MapTestCase);
        }

        public async Task<IEnumerable<TestCaseModelNew>>
            GetReleaseTestCasesAsync(
        int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ReleaseTestCaseGet,
                parameters,
                MapTestCase);
        }

        public async Task<int> CreateReleaseAsync(
            ReleaseRequest request)
        {
            return await _db.ExecuteInTransactionAsync(
                async (connection, transaction) =>
                {
                    var parameters = new[]
                    {
                    new SqlParameter(
                        "@ReleaseName",
                        request.ReleaseName),

                    new SqlParameter(
                        "@Version",
                        request.Version),

                    new SqlParameter(
                        "@EnvironmentId",
                        (object?)request.EnvironmentId ??
                        DBNull.Value),

                    new SqlParameter(
                        "@Description",
                        (object?)request.Description ??
                        DBNull.Value),

                    new SqlParameter(
                        "@HeaderColorStart",
                        (object?)request.HeaderColorStart ??
                        DBNull.Value),

                    new SqlParameter(
                        "@HeaderColorEnd",
                        (object?)request.HeaderColorEnd ??
                        DBNull.Value),

                    new SqlParameter(
                        "@CreatedBy",
                        request.CreatedBy == Guid.Empty
                            ? DBNull.Value
                            : request.CreatedBy)
                        };

                    int releaseId =
                        await _db.ExecuteScalarAsync<int>(
                            SqlDbConstants.ReleaseManagementReleaseInsert,
                            parameters,
                            connection,
                            transaction);

                    foreach (var testSuiteId in
                        (request.TestSuiteIds ?? new()).Distinct())
                    {
                        await _db.ExecuteNonQueryAsync(
                            SqlDbConstants.ReleaseTestSuiteAdd,
                            new[]
                            {
                        new SqlParameter("@ReleaseId", releaseId),
                        new SqlParameter("@TestSuiteId", testSuiteId),
                        new SqlParameter("@AddedBy", request.CreatedBy)
                            },
                            connection,
                            transaction);
                    }

                    foreach (var testCaseId in
                        (request.TestCaseIds ?? new()).Distinct())
                    {
                        await _db.ExecuteNonQueryAsync(
                            SqlDbConstants.ReleaseTestCaseAdd,
                            new[]
                            {
                        new SqlParameter("@ReleaseId", releaseId),
                        new SqlParameter("@TestCaseId", testCaseId),
                        new SqlParameter("@AddedBy", request.CreatedBy)
                            },
                            connection,
                            transaction);
                    }

                    if (request.Workflow != null)
                    {
                        await SaveWorkflowAsync(
                            releaseId,
                            request.Workflow,
                            request.CreatedBy,
                            connection,
                            transaction);
                    }

                    return releaseId;
                });
        }

        public async Task UpdateReleaseAsync(
            int releaseId,
            ReleaseRequest request)
        {
            await _db.ExecuteInTransactionAsync(
                async (connection, transaction) =>
                {
                    var parameters = new[]
                    {
                        new SqlParameter("@ReleaseId", releaseId),
                        new SqlParameter("@ReleaseName", request.ReleaseName),
                        new SqlParameter("@Version", request.Version),
                        new SqlParameter(
                            "@EnvironmentId",
                            (object?)request.EnvironmentId ?? DBNull.Value),
                        new SqlParameter(
                            "@Description",
                            (object?)request.Description ?? DBNull.Value),
                        new SqlParameter(
                            "@HeaderColorStart",
                            (object?)request.HeaderColorStart ?? DBNull.Value),
                        new SqlParameter(
                            "@HeaderColorEnd",
                            (object?)request.HeaderColorEnd ?? DBNull.Value),
                        new SqlParameter(
                            "@ModifiedBy",
                            request.ModifiedBy == Guid.Empty
                                ? DBNull.Value
                                : request.ModifiedBy)
                    };

                    await _db.ExecuteNonQueryAsync(
                        SqlDbConstants.ReleaseManagementReleaseUpdate,
                        parameters,
                        connection,
                        transaction);

                    // Remove existing release composition

                    await _db.ExecuteNonQueryAsync(
                        SqlDbConstants.ReleaseManagementDelete,
                        new[]
                        {
                    new SqlParameter("@ReleaseId", releaseId)
                        },
                        connection,
                        transaction);

                    // Re-add selected test suites

                    foreach (var testSuiteId in
                        (request.TestSuiteIds ?? new()).Distinct())
                    {
                        await _db.ExecuteNonQueryAsync(
                            SqlDbConstants.ReleaseTestSuiteAdd,
                            new[]
                            {
                                new SqlParameter("@ReleaseId", releaseId),
                                new SqlParameter("@TestSuiteId", testSuiteId),
                                new SqlParameter("@AddedBy", request.ModifiedBy)
                            },
                            connection,
                            transaction);
                    }

                    // Re-add selected test cases

                    foreach (var testCaseId in
                        (request.TestCaseIds ?? new()).Distinct())
                    {
                        await _db.ExecuteNonQueryAsync(
                            SqlDbConstants.ReleaseTestCaseAdd,
                            new[]
                            {
                                new SqlParameter("@ReleaseId", releaseId),
                                new SqlParameter("@TestCaseId", testCaseId),
                                new SqlParameter("@AddedBy", request.ModifiedBy)
                            },
                            connection,
                            transaction);
                    }

                    // Save workflow configuration

                    if (request.Workflow != null)
                    {
                        await SaveWorkflowAsync(
                            releaseId,
                            request.Workflow,
                            request.ModifiedBy,
                            connection,
                            transaction);
                    }

                    return true;
                });
        }

        public async Task ToggleStatusAsync(
            int releaseId,
            bool isActive,
            Guid modifiedBy)
                {
                    var parameters = new[]
                    {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@IsActive",
                    isActive),

                new SqlParameter(
                    "@ModifiedBy",
                    modifiedBy)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseManagementToggleStatus,
                parameters);
        }

        public async Task DeleteReleaseAsync(
            int releaseId,
            Guid modifiedBy)
                {
                    var parameters = new[]
                    {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@ModifiedBy",
                    modifiedBy)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseManagementReleaseDelete,
                parameters);
        }

        private async Task SaveWorkflowAsync(
            int releaseId,
            ReleaseWorkflowDto workflow,
            Guid modifiedBy,
            SqlConnection connection,
            SqlTransaction transaction)
        {
            var workflowJson = JsonSerializer.Serialize(
                workflow,
                new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@WorkflowJson",
                    System.Data.SqlDbType.NVarChar,
                    -1)
                {
                    Value = workflowJson
                },

                new SqlParameter(
                    "@ModifiedBy",
                    modifiedBy == Guid.Empty
                        ? DBNull.Value
                        : modifiedBy)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseWorkflowSave,
                parameters,
                connection,
                transaction);
        }

        private async Task<ReleaseWorkflowDto?> GetWorkflowAsync(
            int releaseId)
        {
            ReleaseWorkflowDto? workflow = null;

            var steps = new Dictionary<int, ReleaseWorkflowStepDto>();

            var parameters = new[]
            {
                new SqlParameter("@ReleaseId", releaseId)
            };

            await _db.ExecuteMultipleReaderAsync(
                SqlDbConstants.ReleaseWorkflowGetByReleaseId,
                parameters,
                async reader =>
                {
                    // Result Set 1: Workflow

                    if (await reader.ReadAsync())
                    {
                        workflow = new ReleaseWorkflowDto
                        {
                            IsEnabled = reader.GetBoolean(
                                reader.GetOrdinal("IsEnabled"))
                        };
                    }

                    // Result Set 2: Workflow steps

                    if (!await reader.NextResultAsync())
                        return;

                    while (await reader.ReadAsync())
                    {
                        int stepId = reader.GetInt32(
                            reader.GetOrdinal("StepId"));

                        if (!steps.TryGetValue(stepId, out var step))
                        {
                            step = new ReleaseWorkflowStepDto
                            {
                                StepId = stepId,

                                StepOrder = reader.GetInt32(
                                    reader.GetOrdinal("StepOrder")),

                                StepName = reader.GetString(
                                    reader.GetOrdinal("StepName")),

                                StepType = reader.GetString(
                                    reader.GetOrdinal("StepType")),

                                ExecutionMode = reader.GetString(
                                    reader.GetOrdinal("ExecutionMode")),

                                FailureBehavior = reader.GetString(
                                    reader.GetOrdinal("FailureBehavior")),

                                TestCaseIds = new List<int>()
                            };

                            steps.Add(stepId, step);
                        }

                        int testCaseOrdinal =
                            reader.GetOrdinal("TestCaseId");

                        if (!reader.IsDBNull(testCaseOrdinal))
                        {
                            step.TestCaseIds.Add(
                                reader.GetInt32(testCaseOrdinal));
                        }
                    }

                    // Result Set 3: Notification

                    if (!await reader.NextResultAsync())
                        return;

                    if (workflow != null && await reader.ReadAsync())
                    {
                        string recipientsJson =
                            reader.IsDBNull(
                                reader.GetOrdinal("RecipientEmails"))
                                ? "[]"
                                : reader.GetString(
                                    reader.GetOrdinal("RecipientEmails"));

                        workflow.Notification =
                            new ReleaseWorkflowNotificationDto
                            {
                                IsEnabled = reader.GetBoolean(
                                    reader.GetOrdinal("IsEnabled")),

                                RecipientEmails =
                                    JsonSerializer.Deserialize<List<string>>(
                                        recipientsJson) ?? new(),

                                IncludeTestResults = reader.GetBoolean(
                                    reader.GetOrdinal("IncludeTestResults")),

                                IncludeExecutionLogs = reader.GetBoolean(
                                    reader.GetOrdinal("IncludeExecutionLogs")),

                                SendOnCompletion = reader.GetBoolean(
                                    reader.GetOrdinal("SendOnCompletion"))
                            };
                    }
                });

            if (workflow == null)
                return null;

            workflow.Steps = steps.Values
                .OrderBy(x => x.StepOrder)
                .ToList();

            return workflow;
        }

        public async Task ActivateReleaseAsync(
            int releaseId,
            Guid activatedBy)
                {
                    var parameters = new[]
                    {
                        new SqlParameter(
                            "@ReleaseId",
                            releaseId),

                        new SqlParameter(
                            "@ActivatedBy",
                            activatedBy)
                    };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseManagementReleaseActivate,
                parameters);
        }

    }
}
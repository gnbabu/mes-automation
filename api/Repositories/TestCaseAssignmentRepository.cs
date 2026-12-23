using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using AutomationPortal.Models;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AutomationAPI.Repositories
{
    public class TestCaseAssignmentRepository : ITestCaseAssignmentRepository
    {
        private readonly SqlDataAccessHelper _sqlDataAccessHelper;

        public TestCaseAssignmentRepository(SqlDataAccessHelper sqlDataAccessHelper)
        {
            _sqlDataAccessHelper = sqlDataAccessHelper;
        }

        // Get all assignments by user
        public async Task<IEnumerable<TestCaseAssignmentEntity>> GetAssignmentsByUserIdAsync(
            Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@UserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetTestCaseAssignmentsByUser,
                    parameters,
                    reader =>
                        new TestCaseAssignmentEntity
                        {
                            AssignmentId =
                                reader.GetNullableInt(
                                    "AssignmentId") ?? 0,

                            AssignmentName =
                                reader.GetNullableString(
                                    "AssignmentName") ??
                                string.Empty,

                            AssignmentStatus =
                                reader.GetNullableString(
                                    "AssignmentStatus") ??
                                string.Empty,

                            AssignedUser =
                                reader.GetGuid(
                                    reader.GetOrdinal(
                                        "AssignedUser")),

                            ReleaseName =
                                reader.GetNullableString(
                                    "ReleaseName") ??
                                string.Empty,

                            Environment =
                                reader.GetNullableString(
                                    "Environment") ??
                                string.Empty,

                            ReleaseId =
                                reader.GetNullableInt(
                                    "ReleaseId"),

                            EnvironmentId =
                                reader.GetNullableInt(
                                    "EnvironmentId"),

                            AssignedDate =
                                reader.GetNullableDateTime(
                                    "AssignedDate") ??
                                DateTime.MinValue,

                            AssignedBy =
                                reader.GetGuid(
                                    reader.GetOrdinal(
                                        "AssignedBy")),

                            LastUpdatedDate =
                                reader.GetNullableDateTime(
                                    "LastUpdatedDate") ??
                                DateTime.MinValue,

                            AssignedUserName =
                                reader.GetNullableString(
                                    "AssignedUserName"),

                            AssignedByUserName =
                                reader.GetNullableString(
                                    "AssignedByUserName")
                        });
        }


        public async Task<IEnumerable<AssignedTestCase>>
            GetTestCasesByAssignmentNameAndUserAsync(
                string assignmentName,
                Guid assignedUserId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@AssignmentName",
                    SqlDbType.NVarChar,
                    255)
                {
                    Value = assignmentName
                },

                new SqlParameter(
                    "@AssignedUser",
                    SqlDbType.UniqueIdentifier)
                    {
                        Value = assignedUserId
                    }
                };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetTestCasesByAssignmentNameAndUser,
                    parameters,
                    reader =>
                        new AssignedTestCase
                        {
                            AssignmentTestCaseId =
                                reader.GetNullableInt(
                                    "AssignmentTestCaseId") ?? 0,

                            AssignmentId =
                                reader.GetNullableInt(
                                    "AssignmentId") ?? 0,

                            TestCaseId =
                                reader.GetNullableInt(
                                    "TestCaseId") ?? 0,

                            TestCaseDescription =
                                reader.GetNullableString(
                                    "TestCaseDescription") ??
                                string.Empty,

                            TestCaseStatus =
                                reader.GetNullableString(
                                    "TestCaseStatus") ??
                                string.Empty,

                            ClassName =
                                reader.GetNullableString(
                                    "ClassName") ??
                                string.Empty,

                            MethodName =
                                reader.GetNullableString(
                                    "MethodName") ??
                                string.Empty,

                            Priority =
                                reader.GetNullableString(
                                    "Priority") ??
                                string.Empty,

                            StartTime =
                                reader.GetNullableDateTime(
                                    "StartTime"),

                            EndTime =
                                reader.GetNullableDateTime(
                                    "EndTime"),

                            Duration =
                                reader.GetNullableDouble(
                                    "Duration"),

                            ErrorMessage =
                                reader.GetNullableString(
                                    "ErrorMessage"),

                            AssignedUserId =
                                reader.GetGuid(
                                    reader.GetOrdinal(
                                        "AssignedUserId")),

                            AssignedUserName =
                                reader.GetNullableString(
                                    "AssignedUserName") ??
                                string.Empty,

                            Environment =
                                reader.GetNullableString(
                                    "Environment") ??
                                string.Empty,

                            HasScreenshots =
                                reader.GetNullableBool(
                                    "HasScreenshots") ?? false,

                            HasLogs =
                                reader.GetNullableBool(
                                    "HasLogs") ?? false
                        });
        }

        public async Task<IEnumerable<AssignedTestCase>> GetAllAssignedTestCasesForReleaseAsync(int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    SqlDbType.Int)
                {
                    Value = releaseId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetAllAssignedTestCasesForRelease,
                    parameters,
                    reader =>
                        new AssignedTestCase
                        {
                            AssignmentTestCaseId =
                                reader.GetNullableInt(
                                    "AssignmentTestCaseId") ?? 0,

                            AssignmentId =
                                reader.GetNullableInt(
                                    "AssignmentId") ?? 0,

                            TestCaseId =
                                reader.GetNullableInt(
                                    "TestCaseId") ?? 0,

                            TestCaseDescription =
                                reader.GetNullableString(
                                    "TestCaseDescription") ??
                                string.Empty,

                            TestCaseStatus =
                                reader.GetNullableString(
                                    "TestCaseStatus") ??
                                string.Empty,

                            ClassName =
                                reader.GetNullableString(
                                    "ClassName") ??
                                string.Empty,

                            MethodName =
                                reader.GetNullableString(
                                    "MethodName") ??
                                string.Empty,

                            Priority =
                                reader.GetNullableString(
                                    "Priority") ??
                                string.Empty,

                            StartTime =
                                reader.GetNullableDateTime(
                                    "StartTime"),

                            EndTime =
                                reader.GetNullableDateTime(
                                    "EndTime"),

                            Duration =
                                reader.GetNullableDouble(
                                    "Duration"),

                            ErrorMessage =
                                reader.GetNullableString(
                                    "ErrorMessage"),

                            AssignedUserId =
                                reader.GetGuid(
                                    reader.GetOrdinal(
                                        "AssignedUserId")),

                            AssignedUserName =
                                reader.GetNullableString(
                                    "AssignedUserName") ??
                                string.Empty,

                            Environment =
                                reader.GetNullableString(
                                    "Environment") ??
                                string.Empty,

                            HasScreenshots =
                                reader.GetNullableBool(
                                    "HasScreenshots") ?? false,

                            HasLogs =
                                reader.GetNullableBool(
                                    "HasLogs") ?? false
                        });
        }

        public async Task<int>
            CreateOrUpdateAssignmentWithTestCasesAsync(
                AssignmentCreateUpdateRequest request)
        {
            var table = new DataTable();

            table.Columns.Add(
                "TestCaseId",
                typeof(int));

            foreach (
                var testCase in
                request.TestCases.DistinctBy(
                    x => x.TestCaseId))
            {
                table.Rows.Add(
                    testCase.TestCaseId);
            }

            var testCaseParameter =
                new SqlParameter(
                    "@TestCases",
                    SqlDbType.Structured)
                {
                    TypeName =
                        "aut.TestCaseIdType",

                    Value =
                        table
                };

            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    SqlDbType.Int)
                {
                    Value =
                        request.ReleaseId
                },

                new SqlParameter(
                    "@AssignedUserId",
                    SqlDbType.UniqueIdentifier)
                {
                    Value =
                        request.AssignedUser
                },

                new SqlParameter(
                    "@AssignmentStatus",
                    SqlDbType.NVarChar,
                    50)
                {
                    Value =
                        request.AssignmentStatus
                },

                new SqlParameter(
                    "@AssignmentBehavior",
                    SqlDbType.NVarChar,
                    20)
                {
                    Value =
                        request.AssignmentBehavior ??
                        "add"
                },

                new SqlParameter(
                    "@AssignedBy",
                    SqlDbType.UniqueIdentifier)
                {
                    Value =
                        request.AssignedBy
                },

                testCaseParameter
            };

            return await _sqlDataAccessHelper
                .ExecuteScalarAsync<int>(
                    SqlDbConstants
                        .CreateOrUpdateAssignmentWithTestCases,
                    parameters);
        }

        public async Task<string?> GetReleaseLifecycleForAssignmentAsync(int assignmentId)
        {
            var parameters = new[]
            {
                new SqlParameter("@AssignmentId", SqlDbType.Int) { Value = assignmentId }
            };

            return await _sqlDataAccessHelper.ExecuteScalarAsync<string>(
                SqlDbConstants.GetAssignmentReleaseLifecycle,
                parameters);
        }

        public async Task<bool> UpdateAssignedTestCaseStatusAsync(AssignedTestCaseStatusUpdate request)
        {
            var parameters = new[]
            {
                    new SqlParameter("@AssignmentTestCaseId", SqlDbType.Int){ Value = request.AssignmentTestCaseId },
                    new SqlParameter("@TestCaseStatus", SqlDbType.NVarChar, 100){ Value = (object?)request.TestCaseStatus ?? DBNull.Value },
                    new SqlParameter("@StartTime", SqlDbType.DateTime2){ Value = (object?)request.StartTime ?? DBNull.Value },
                    new SqlParameter("@EndTime", SqlDbType.DateTime2){ Value = (object?)request.EndTime ?? DBNull.Value },
                    new SqlParameter("@Duration", SqlDbType.Float) { Value = request.Duration },
                    new SqlParameter("@ErrorMessage", SqlDbType.NVarChar, -1){ Value = (object?)request.ErrorMessage ?? DBNull.Value }
            };

            // Stored procedure returns 1 or 0
            var result = await _sqlDataAccessHelper.ExecuteScalarAsync<int>(SqlDbConstants.UpdateAssignedTestCaseStatus, parameters);

            return result == 1;
        }

        public async Task<IEnumerable<EnvironmentModel>>
            GetEnvironmentsAsync()
        {
            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants.GetEnvironments,
                    Array.Empty<SqlParameter>(),
                    reader => new EnvironmentModel
                    {
                        EnvironmentId =
                            reader.GetNullableInt(
                                "EnvironmentId") ?? 0,

                        EnvironmentName =
                            reader.GetNullableString(
                                "EnvironmentName") ?? string.Empty,

                        IsActive =
                            reader.GetNullableBool(
                                "IsActive") ?? false
                    });
        }

        public async Task<IEnumerable<ReleaseModel>>
            GetReleasesByEnvironmentAsync(
        int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EnvironmentId",
                    SqlDbType.Int)
                {
                    Value = environmentId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetReleasesByEnvironment,
                    parameters,
                    reader => new ReleaseModel
                    {
                        ReleaseId =
                            reader.GetNullableInt(
                                "ReleaseId") ?? 0,

                        ReleaseName =
                            reader.GetNullableString(
                                "ReleaseName") ?? string.Empty,

                        Version =
                            reader.GetNullableString(
                                "Version") ?? string.Empty,

                        EnvironmentId =
                            reader.GetNullableInt(
                                "EnvironmentId") ?? 0,

                        EnvironmentName =
                            reader.GetNullableString(
                                "EnvironmentName") ?? string.Empty,

                        ReleaseLifecycle =
                            reader.GetNullableString(
                                "ReleaseLifecycle") ?? string.Empty
                    });
        }

        public async Task<IEnumerable<TestSuiteAssignmentModel>>
            GetTestSuitesByReleaseAsync(
        int releaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    SqlDbType.Int)
                {
                    Value = releaseId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetTestSuitesByRelease,
                    parameters,
                    reader =>
                        new TestSuiteAssignmentModel
                        {
                            TestSuiteId =
                                reader.GetNullableInt(
                                    "TestSuiteId") ?? 0,

                            TestSuiteName =
                                reader.GetNullableString(
                                    "TestSuiteName") ?? string.Empty,

                            Version =
                                reader.GetNullableString(
                                    "Version") ?? string.Empty,

                            TestCaseCount =
                                reader.GetNullableInt(
                                    "TestCaseCount") ?? 0,

                            Status =
                                reader.GetNullableString(
                                    "Status") ?? string.Empty
                        });
        }

        public async Task<IEnumerable<TestCaseAssignmentModel>> GetTestCasesByTestSuiteAsync(int testSuiteId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    SqlDbType.Int)
                {
                    Value = testSuiteId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetTestCasesByTestSuite,
                    parameters,
                    reader =>
                        new TestCaseAssignmentModel
                        {
                            TestCaseId =
                                reader.GetNullableInt(
                                    "TestCaseId") ?? 0,

                            TestSuiteId =
                                reader.GetNullableInt(
                                    "TestSuiteId") ?? 0,

                            TestCaseName =
                                reader.GetNullableString(
                                    "TestCaseName") ??
                                string.Empty,

                            TestCaseDescription =
                                reader.GetNullableString(
                                    "TestCaseDescription"),

                            EntryMethod =
                                reader.GetNullableString(
                                    "EntryMethod") ??
                                string.Empty,

                            DisplayOrder =
                                reader.GetNullableInt(
                                    "DisplayOrder") ?? 0,

                            IsActive =
                                reader.GetNullableBool(
                                    "IsActive") ?? false,

                            EstimatedDurationSeconds =
                                reader.GetNullableInt(
                                    "EstimatedDurationSeconds"),

                            TestCaseTypeId =
                                reader.GetNullableInt(
                                    "TestCaseTypeId"),

                            TestCaseTypeName =
                                reader.GetNullableString(
                                    "TestCaseTypeName") ??
                                string.Empty
                        });
        }

        public async Task<IEnumerable<CurrentAssignmentModel>>
            GetAssignmentsByReleaseAsync(
                int releaseId,
                bool includeInactive)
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
                    "@IncludeInactive",
                    SqlDbType.Bit)
                {
                    Value = includeInactive
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants.GetAssignmentsByRelease,
                    parameters,
                    reader => new CurrentAssignmentModel
                    {
                        TestCaseAssignmentId =
                            reader.GetInt32(
                                reader.GetOrdinal(
                                    "TestCaseAssignmentId")),

                        TestCaseId =
                            reader.GetInt32(
                                reader.GetOrdinal(
                                    "TestCaseId")),

                        TestCaseName =
                            reader.GetNullableString(
                                "TestCaseName") ??
                            string.Empty,

                        TestCaseDescription =
                            reader.GetNullableString(
                                "TestCaseDescription") ??
                            string.Empty,

                        AssignedUserId =
                            reader.GetGuid(
                                reader.GetOrdinal(
                                    "AssignedUserId")),

                        AssignedUserName =
                            reader.GetNullableString(
                                "AssignedUserName") ??
                            string.Empty,

                        AssignmentStatusName =
                            reader.GetNullableString(
                                "AssignmentStatusName") ??
                            string.Empty,

                        IsActive =
                            reader.GetNullableBool(
                                "IsActive") ?? false,

                        CreatedDateTime =
                            reader.GetDateTime(
                                reader.GetOrdinal(
                                    "CreatedDateTime")),

                        ModifiedDateTime =
                            reader.GetNullableDateTime("ModifiedDateTime")
                    });
        }

        public async Task<IEnumerable<UserAssignmentModel>> GetUsersAsync()
        {
            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants.GetTestCaseAssignmentUsers,
                    Array.Empty<SqlParameter>(),
                    reader => new UserAssignmentModel
                    {
                        UserId =
                            reader.GetGuid(
                                reader.GetOrdinal("UserId")),

                        UserName =
                            reader.GetNullableString("UserName")
                            ?? string.Empty,

                        FirstName =
                            reader.GetNullableString("FirstName")
                            ?? string.Empty,

                        LastName =
                            reader.GetNullableString("LastName")
                            ?? string.Empty
                    });
        }

        public async Task<int> UnassignTestCaseAsync(int testCaseAssignmentId, Guid modifiedBy)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value =
                        testCaseAssignmentId
                },

                new SqlParameter(
                    "@ModifiedBy",
                    SqlDbType.UniqueIdentifier)
                {
                    Value =
                        modifiedBy
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteScalarAsync<int>(
                    SqlDbConstants
                        .UnassignTestCase,
                    parameters);
        }

        public async Task<IEnumerable<TestCaseAssignmentHistoryModel>> GetAssignmentHistoryByEnvironmentAndReleaseAsync(int environmentId, int releaseId)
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
                    "@ReleaseId",
                    SqlDbType.Int)
                {
                    Value = releaseId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetTestCaseAssignmentHistoryByEnvironmentAndRelease,
                    parameters,
                    reader =>
                        new TestCaseAssignmentHistoryModel
                        {
                            AuditId =
                                reader.GetNullableInt(
                                    "AuditId") ?? 0,

                            Operation =
                                reader.GetNullableString(
                                    "Operation") ??
                                string.Empty,

                            OperationDisplay =
                                reader.GetNullableString(
                                    "OperationDisplay") ??
                                string.Empty,

                            DateOfAction =
                                reader.GetNullableDateTime(
                                    "DateOfAction") ??
                                DateTime.MinValue,

                            TestCaseAssignmentId =
                                reader.GetNullableInt(
                                    "TestCaseAssignmentId") ?? 0,

                            ReleaseId =
                                reader.GetNullableInt(
                                    "ReleaseId") ?? 0,

                            ReleaseName =
                                reader.GetNullableString(
                                    "ReleaseName") ??
                                string.Empty,

                            EnvironmentId =
                                reader.GetNullableInt(
                                    "EnvironmentId") ?? 0,

                            EnvironmentName =
                                reader.GetNullableString(
                                    "EnvironmentName") ??
                                string.Empty,

                            TestCaseId =
                                reader.GetNullableInt(
                                    "TestCaseId") ?? 0,

                            TestCaseName =
                                reader.GetNullableString(
                                    "TestCaseName") ??
                                string.Empty,

                            AssignmentStatusId =
                                reader.GetNullableInt(
                                    "AssignmentStatusId") ?? 0,

                            AssignmentStatusName =
                                reader.GetNullableString(
                                    "AssignmentStatusName") ??
                                string.Empty,

                            AssignedUserId =
                                reader.GetNullableGuid(
                                    "AssignedUserId"),

                            AssignedUserName =
                                reader.GetNullableString(
                                    "AssignedUserName") ??
                                string.Empty,

                            ChangedBy =
                                reader.GetNullableGuid(
                                    "ChangedBy"),

                            ChangedByName =
                                reader.GetNullableString(
                                    "ChangedByName") ??
                                string.Empty,

                            IsActive =
                                reader.GetNullableBool(
                                    "IsActive") ?? false
                        });
        }

        public async Task<IEnumerable<TestCaseAssignmentHistoryModel>> GetAssignmentHistoryByAssignmentIdAsync(int testCaseAssignmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = testCaseAssignmentId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetTestCaseAssignmentHistoryByAssignmentId,
                    parameters,
                    reader =>
                        new TestCaseAssignmentHistoryModel
                        {
                            AuditId =
                                reader.GetNullableInt(
                                    "AuditId") ?? 0,

                            Operation =
                                reader.GetNullableString(
                                    "Operation") ??
                                string.Empty,

                            OperationDisplay =
                                reader.GetNullableString(
                                    "OperationDisplay") ??
                                string.Empty,

                            DateOfAction =
                                reader.GetNullableDateTime(
                                    "DateOfAction") ??
                                DateTime.MinValue,

                            TestCaseAssignmentId =
                                reader.GetNullableInt(
                                    "TestCaseAssignmentId") ?? 0,

                            ReleaseId =
                                reader.GetNullableInt(
                                    "ReleaseId") ?? 0,

                            ReleaseName =
                                reader.GetNullableString(
                                    "ReleaseName") ??
                                string.Empty,

                            EnvironmentId =
                                reader.GetNullableInt(
                                    "EnvironmentId") ?? 0,

                            EnvironmentName =
                                reader.GetNullableString(
                                    "EnvironmentName") ??
                                string.Empty,

                            TestCaseId =
                                reader.GetNullableInt(
                                    "TestCaseId") ?? 0,

                            TestCaseName =
                                reader.GetNullableString(
                                    "TestCaseName") ??
                                string.Empty,

                            AssignmentStatusId =
                                reader.GetNullableInt(
                                    "AssignmentStatusId") ?? 0,

                            AssignmentStatusName =
                                reader.GetNullableString(
                                    "AssignmentStatusName") ??
                                string.Empty,

                            AssignedUserId =
                                reader.GetNullableGuid(
                                    "AssignedUserId"),

                            AssignedUserName =
                                reader.GetNullableString(
                                    "AssignedUserName") ??
                                string.Empty,

                            ChangedBy =
                                reader.GetNullableGuid(
                                    "ChangedBy"),

                            ChangedByName =
                                reader.GetNullableString(
                                    "ChangedByName") ??
                                string.Empty,

                            IsActive =
                                reader.GetNullableBool(
                                    "IsActive") ?? false
                        });
        }

        public async Task<int?> GetEnvironmentIdForAssignmentAsync(int testCaseAssignmentId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseAssignmentId",
                    testCaseAssignmentId)
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    SqlDbConstants.GetTestCaseAssignmentEnvironment,
                    parameters,
                    reader =>
                        reader.GetNullableInt("EnvironmentId")
                );

            return result.FirstOrDefault();
        }

        public async Task<IEnumerable<TestCaseAssignmentModel>> GetReleaseTestCasesByTestSuiteAsync(
            int releaseId,
            int testSuiteId)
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
                    "@TestSuiteId",
                    SqlDbType.Int)
                {
                    Value = testSuiteId
                }
            };

            return await _sqlDataAccessHelper
                .ExecuteReaderAsync(
                    SqlDbConstants
                        .GetReleaseTestCasesByTestSuite,
                    parameters,
                    reader =>
                        new TestCaseAssignmentModel
                        {
                            TestCaseId =
                                reader.GetNullableInt(
                                    "TestCaseId") ?? 0,

                            TestSuiteId =
                                reader.GetNullableInt(
                                    "TestSuiteId") ?? 0,

                            TestCaseName =
                                reader.GetNullableString(
                                    "TestCaseName") ??
                                string.Empty,

                            TestCaseDescription =
                                reader.GetNullableString(
                                    "TestCaseDescription"),

                            EntryMethod =
                                reader.GetNullableString(
                                    "EntryMethod") ??
                                string.Empty,

                            DisplayOrder =
                                reader.GetNullableInt(
                                    "DisplayOrder") ?? 0,

                            IsActive =
                                reader.GetNullableBool(
                                    "IsActive") ?? false,

                            EstimatedDurationSeconds =
                                reader.GetNullableInt(
                                    "EstimatedDurationSeconds"),

                            TestCaseTypeId =
                                reader.GetNullableInt(
                                    "TestCaseTypeId"),

                            TestCaseTypeName =
                                reader.GetNullableString(
                                    "TestCaseTypeName") ??
                                string.Empty
                        });
        }

    }
}

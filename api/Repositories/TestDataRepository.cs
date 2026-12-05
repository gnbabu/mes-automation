using System.Text.Json;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class TestDataRepository : ITestDataRepository
    {
        private readonly SqlDataAccessHelper _db;

        public TestDataRepository(SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<IEnumerable<TestDataTestCase>> GetMyTestCasesAsync(Guid userId, int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@EnvironmentId", environmentId)
            };

            return await _db.ExecuteReaderAsync(SqlDbConstants.TestDataGetMyTestCases, parameters, reader => new TestDataTestCase
            {
                AssignmentTestCaseId = reader.GetNullableInt("AssignmentTestCaseId") ?? 0,
                LibraryName = reader.GetNullableString("LibraryName") ?? "",
                ClassName = reader.GetNullableString("ClassName") ?? "",
                MethodName = reader.GetNullableString("MethodName") ?? "",
                TestCaseId = reader.GetNullableString("TestCaseId"),
                TestCaseDescription = reader.GetNullableString("TestCaseDescription"),
                ReleaseId = reader.GetNullableInt("ReleaseId")
            });
        }


        public async Task<IEnumerable<TestDataTestCaseV2>> GetMyTestCasesAsyncV2(
            Guid userId,
            int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@EnvironmentId", environmentId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.TestDataGetMyTestCases,
                parameters,
                reader => new TestDataTestCaseV2
                {
                    TestCaseAssignmentId = reader.GetNullableInt("TestCaseAssignmentId") ?? 0,

                    TestCaseId = reader.GetNullableInt("TestCaseId") ?? 0,

                    TestCaseName = reader.GetNullableString("TestCaseName") ?? string.Empty,

                    TestCaseDescription = reader.GetNullableString("TestCaseDescription"),

                    EntryMethod = reader.GetNullableString("EntryMethod") ?? string.Empty,

                    TestSuiteId = reader.GetNullableInt("TestSuiteId") ?? 0,

                    TestSuiteName = reader.GetNullableString("TestSuiteName") ?? string.Empty,

                    ActiveLocationPath = reader.GetNullableString("ActiveLocationPath"),

                    ReleaseId = reader.GetNullableInt("ReleaseId") ?? 0,

                    ReleaseName = reader.GetNullableString("ReleaseName") ?? string.Empty,

                    EnvironmentId = reader.GetNullableInt("EnvironmentId") ?? 0,

                    FlowName = reader.GetNullableString("FlowName")
                });
        }

        public async Task<TestDataAssignmentV2?> ResolveAssignmentAsyncV2(int testCaseAssignmentId)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestCaseAssignmentId", testCaseAssignmentId)
            };

            var rows = await _db.ExecuteReaderAsync(
                SqlDbConstants.TestDataResolveAssignment,
                parameters,
                reader => new TestDataAssignmentV2
                {
                    TestCaseAssignmentId = reader.GetNullableInt("TestCaseAssignmentId") ?? 0,

                    TestCaseId = reader.GetNullableInt("TestCaseId") ?? 0,

                    TestCaseName = reader.GetNullableString("TestCaseName") ?? string.Empty,

                    TestCaseDescription = reader.GetNullableString("TestCaseDescription"),

                    TestSuiteId = reader.GetNullableInt("TestSuiteId") ?? 0,

                    AssignedUserId = reader.GetNullableGuid("AssignedUserId"),

                    EnvironmentId = reader.GetNullableInt("EnvironmentId") ?? 0,

                    ReleaseId = reader.GetNullableInt("ReleaseId") ?? 0,

                    EntryMethod = reader.GetNullableString("EntryMethod") ?? string.Empty,

                    ActiveLocationPath = reader.GetNullableString("ActiveLocationPath")
                });

            return rows.FirstOrDefault();
        }

        public async Task<TestDataAssignment?> ResolveAssignmentAsync(int assignmentTestCaseId)
        {
            var parameters = new[] { new SqlParameter("@AssignmentTestCaseId", assignmentTestCaseId) };

            var rows = await _db.ExecuteReaderAsync(SqlDbConstants.TestDataResolveAssignment, parameters, reader => new TestDataAssignment
            {
                AssignmentTestCaseId = reader.GetNullableInt("AssignmentTestCaseId") ?? 0,
                LibraryName = reader.GetNullableString("LibraryName") ?? "",
                ClassName = reader.GetNullableString("ClassName") ?? "",
                MethodName = reader.GetNullableString("MethodName") ?? "",
                TestCaseId = reader.GetNullableString("TestCaseId"),
                AssignedUser = reader.GetNullableGuid("AssignedUser"),
                EnvironmentId = reader.GetNullableInt("EnvironmentId"),
                ReleaseId = reader.GetNullableInt("ReleaseId"),
                ReleaseFolderPath = reader.GetNullableString("ReleaseFolderPath")
            });

            return rows.FirstOrDefault();
        }

        public async Task<IEnumerable<AutomationDataSection>> UpsertModelSectionsAsync(string flowName, IEnumerable<string> sectionNames)
        {
            var parameters = new[]
            {
                new SqlParameter("@FlowName", flowName),
                new SqlParameter("@SectionNames", JsonSerializer.Serialize(sectionNames))
            };

            return await _db.ExecuteReaderAsync(SqlDbConstants.UpsertModelSections, parameters, reader => new AutomationDataSection
            {
                SectionId = reader.GetNullableInt("SectionID"),
                SectionName = reader.GetNullableString("SectionName"),
                FlowName = reader.GetNullableString("FlowName"),
                IsFromModel = reader.GetBoolean(reader.GetOrdinal("IsFromModel"))
            });
        }

        public async Task<TestDataDocumentRecord?> GetDocumentAsync(string libraryName, string className, string methodName, Guid? userId, int environmentId)
        {
            var parameters = KeyParameters(libraryName, className, methodName).Concat(new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@EnvironmentId", environmentId)
            }).ToArray();

            var rows = await _db.ExecuteReaderAsync(SqlDbConstants.TestCaseDataGet, parameters, reader => new TestDataDocumentRecord
            {
                TestCaseDataId = reader.GetNullableInt("TestCaseDataId") ?? 0,
                FlowName = reader.GetNullableString("FlowName") ?? "",
                DataJson = reader.GetNullableString("DataJson") ?? "{}",
                Version = reader.GetInt64(reader.GetOrdinal("Version")),
                ModifiedOn = reader.GetNullableDateTime("ModifiedOn")
            });

            return rows.FirstOrDefault();
        }

        public async Task<TestDataSaveResult> SaveDocumentAsync(string libraryName, string className, string methodName,
            Guid userId, int environmentId, string flowName, string dataJson, long? expectedVersion)
        {
            var parameters = KeyParameters(libraryName, className, methodName).Concat(new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@EnvironmentId", environmentId),
                new SqlParameter("@FlowName", flowName),
                new SqlParameter("@DataJson", dataJson),
                new SqlParameter("@ExpectedVersion", (object?)expectedVersion ?? DBNull.Value)
            }).ToArray();

            var rows = await _db.ExecuteReaderAsync(SqlDbConstants.TestCaseDataSave, parameters, reader => new TestDataSaveResult
            {
                TestCaseDataId = reader.GetNullableInt("TestCaseDataId"),
                IsNew = reader.GetBoolean(reader.GetOrdinal("IsNew")),
                IsConflict = reader.GetBoolean(reader.GetOrdinal("IsConflict")),
                Version = reader.IsDBNull(reader.GetOrdinal("Version")) ? null : reader.GetInt64(reader.GetOrdinal("Version"))
            });

            return rows.First();
        }

        public async Task<IEnumerable<TestDataCopySource>> GetCopySourcesAsync(string libraryName, string className, string methodName,
            string flowName, Guid userId, int environmentId)
        {
            var parameters = KeyParameters(libraryName, className, methodName).Concat(new[]
            {
                new SqlParameter("@FlowName", flowName),
                new SqlParameter("@UserId", userId),
                new SqlParameter("@EnvironmentId", environmentId)
            }).ToArray();

            return await _db.ExecuteReaderAsync(SqlDbConstants.TestCaseDataGetCopySources, parameters, reader => new TestDataCopySource
            {
                LibraryName = reader.GetNullableString("LibraryName") ?? "",
                ClassName = reader.GetNullableString("ClassName") ?? "",
                MethodName = reader.GetNullableString("MethodName") ?? "",
                TestCaseId = reader.GetNullableString("TestCaseId")
            });
        }

        private static SqlParameter[] KeyParameters(string libraryName, string className, string methodName) => new[]
        {
            new SqlParameter("@LibraryName", libraryName),
            new SqlParameter("@ClassName", className),
            new SqlParameter("@MethodName", methodName)
        };

        public async Task<TestDataDocumentRecord?> GetDocumentAsyncV2(
            int testCaseId,
            int releaseId,
            Guid userId,
            int environmentId)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestCaseId", testCaseId),
                new SqlParameter("@ReleaseId", releaseId),
                new SqlParameter("@EnvironmentId", environmentId),
                new SqlParameter("@UserId", userId)
            };

            var rows = await _db.ExecuteReaderAsync(
                SqlDbConstants.TestDataManagementGetData,
                parameters,
                reader => new TestDataDocumentRecord
                {
                    TestCaseDataId =
                        reader.GetNullableInt("TestCaseDataId") ?? 0,

                    DataJson =
                        reader.GetNullableString("DataJson") ?? "{}",

                    Version =
                        reader.GetInt64(
                            reader.GetOrdinal("Version")
                        ),

                    ModifiedOn =
                        reader.GetNullableDateTime("ModifiedOn")
                });

            return rows.FirstOrDefault();
        }

        public async Task<TestDataSaveResult> SaveDocumentAsyncV2(
            int testCaseId,
            int releaseId,
            Guid userId,
            int environmentId,
            string dataJson,
            long? expectedVersion)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseId",
                    testCaseId
                ),

                new SqlParameter(
                    "@ReleaseId",
                    releaseId
                ),

                new SqlParameter(
                    "@UserId",
                    userId
                ),

                new SqlParameter(
                    "@EnvironmentId",
                    environmentId
                ),

                new SqlParameter(
                    "@DataJson",
                    dataJson
                ),

                new SqlParameter(
                    "@ExpectedVersion",
                    (object?)expectedVersion ?? DBNull.Value
                )
            };

            var rows = await _db.ExecuteReaderAsync(
                SqlDbConstants.TestDataManagementSaveData,
                parameters,
                reader => new TestDataSaveResult
                {
                    TestCaseDataId =
                        reader.GetNullableInt("TestCaseDataId"),

                    IsNew =
                        reader.GetBoolean(
                            reader.GetOrdinal("IsNew")
                        ),

                    IsConflict =
                        reader.GetBoolean(
                            reader.GetOrdinal("IsConflict")
                        ),

                    Version =
                        reader.IsDBNull(
                            reader.GetOrdinal("Version")
                        )
                            ? null
                            : reader.GetInt64(
                                reader.GetOrdinal("Version")
                            )
                });

            return rows.First();
        }

        public async Task<IEnumerable<TestDataCopySourceV2>> GetCopySourcesAsyncV2(
            int testCaseId,
            int releaseId,
            int environmentId,
            Guid userId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseId",
                    testCaseId
                ),
                new SqlParameter(
                    "@ReleaseId",
                    releaseId
                ),
                new SqlParameter(
                    "@EnvironmentId",
                    environmentId
                ),
                new SqlParameter(
                    "@UserId",
                    userId
                )
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.TestDataManagementGetCopySources,
                parameters,
                reader => new TestDataCopySourceV2
                {
                    TestCaseId =
                        reader.GetNullableInt("TestCaseId") ?? 0,

                    TestCaseName =
                        reader.GetNullableString("TestCaseName")
                        ?? string.Empty,

                    TestCaseDescription =
                        reader.GetNullableString(
                            "TestCaseDescription"
                        ),

                    ReleaseId =
                        reader.GetNullableInt("ReleaseId") ?? 0
                }
            );
        }

    }
}

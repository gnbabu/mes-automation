using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;

using Microsoft.Data.SqlClient;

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

            return releases.FirstOrDefault();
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
                    (object?)request.CreatedBy ??
                    DBNull.Value)
            };

            var releaseId =
                await _db.ExecuteScalarAsync<int>(
                    SqlDbConstants.ReleaseManagementReleaseInsert,
                    parameters);

            await AddTestSuitesAsync(
                releaseId,
                request.TestSuiteIds ?? [],
                request.CreatedBy);

            await AddTestCasesAsync(
                releaseId,
                request.TestCaseIds ?? [],
                request.CreatedBy);

            return releaseId;
        }

        public async Task UpdateReleaseAsync(
            int releaseId,
            ReleaseRequest request)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId),

                new SqlParameter(
                    "@ReleaseName",
                    request.ReleaseName),

                new SqlParameter(
                    "@Version",
                    request.Version),

                new SqlParameter(
                    "@EnvironmentId",
                    request.EnvironmentId),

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
                    "@ModifiedBy",
                    (object?)request.ModifiedBy ??
                    DBNull.Value)
            };

            //
            // Update release information
            //

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseManagementReleaseUpdate,
                parameters);

            var mgmParameters = new[]
            {
                new SqlParameter(
                    "@ReleaseId",
                    releaseId)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.ReleaseManagementDelete,
                mgmParameters);

            //
            // Add selected test suites
            //

            if (request.TestSuiteIds != null)
            {
                foreach (var testSuiteId in
                    request.TestSuiteIds.Distinct())
                {
                    await AddTestSuiteAsync(
                        releaseId,
                        testSuiteId,
                        request.ModifiedBy);
                }
            }

            //
            // Add selected test cases
            //

            if (request.TestCaseIds?.Any() == true)
            {
                await AddTestCasesAsync(
                    releaseId,
                    request.TestCaseIds,
                    request.ModifiedBy);
            }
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
using Automation.TestSuite.Worker.Helpers;
using Automation.TestSuite.Worker.Interfaces;
using Automation.TestSuite.Worker.Models;
using Microsoft.Data.SqlClient;
using Shared.Helpers;

namespace Automation.TestSuite.Worker.Repositories
{
    public class TestSuiteRepository : ITestSuiteRepository
    {
        private readonly SqlDataAccessHelper _db;

        public TestSuiteRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task InsertTestCaseAsync(
            int testSuiteId,
            TestCaseManifest testCase)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@TestCaseName",
                    testCase.TestCaseName),

                new SqlParameter(
                    "@TestCaseDescription",
                    testCase.TestCaseDescription),

                new SqlParameter(
                    "@EntryClass",
                    testCase.EntryClass),

                new SqlParameter(
                    "@EntryMethod",
                    testCase.EntryMethod),

                new SqlParameter(
                    "@FlowName",
                    testCase.FlowName),

                new SqlParameter(
                    "@DisplayOrder",
                    testCase.DisplayOrder),

                new SqlParameter(
                    "@EstimatedDurationSeconds",
                    testCase.EstimatedDurationSeconds),

                new SqlParameter(
                    "@CreatedBy",
                    AppConstants.TestSuiteExtractionWorkerGuid)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestCaseInsert,
                parameters);
        }

        public async Task UpdateStatusAsync(
            int testSuiteId,
            string status)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@Status",
                    status)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteUpdateStatus,
                parameters);
        }

        public async Task UpdateEntryAssembly(
            int testSuiteId,
            string assemblyName)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@EntryAssembly",
                    assemblyName)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteUpdateEntryAssembly,
                parameters);
        }

        public async Task UpdateActiveFolderPathAsync(
            int testSuiteId,
            string activeFolderPath)
                {
                    var parameters = new[]
                    {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@ActiveFolderPath",
                    activeFolderPath)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteUpdateActiveFolderPath,
                parameters);
        }

        public async Task UpdateArchiveFolderPathAsync(
            int testSuiteId,
            string archiveFolderPath)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@ArchiveFolderPath",
                    archiveFolderPath)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteUpdateArchiveFolderPath,
                parameters);
        }

        public async Task MarkExtractedAsync(
            int testSuiteId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteMarkExtracted,
                parameters);
        }

        public async Task MarkActivatedAsync(
            int testSuiteId, string activeLocation)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@ActiveLocationPath",
                    activeLocation)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteMarkActivated,
                parameters);
        }

        public async Task MarkFailedAsync(
            int testSuiteId,
            string status)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId),

                new SqlParameter(
                    "@Status",
                    status)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteMarkFailed,
                parameters);
        }

        public async Task<TestSuiteModel?> GetByIdAsync(
            int testSuiteId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId)
            };

            var results =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants.TestSuiteGetById,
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

                        DocumentId =
                            reader.GetInt32(
                                reader.GetOrdinal("DocumentId")),

                        Status =
                            reader.GetString(
                                reader.GetOrdinal("StatusCode")),

                        IsExtracted =
                            reader.GetBoolean(
                                reader.GetOrdinal("IsExtracted"))
                    });

            return results.FirstOrDefault();
        }

        public async Task<int> CreateAsync(
            string testSuiteName,
            string version,
            string releaseNotes,
            Guid createdBy,
            int documentId)
                {
                    var parameters = new[]
                    {
                new SqlParameter(
                    "@TestSuiteName",
                    testSuiteName),

                new SqlParameter(
                    "@Version",
                    version),

                new SqlParameter(
                    "@ReleaseNotes",
                    (object?)releaseNotes ?? DBNull.Value),

                new SqlParameter(
                    "@CreatedBy",
                    createdBy),

                new SqlParameter(
                    "@IsDeleted",
                    false),

                new SqlParameter(
                    "@DocumentId",
                    documentId)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.TestSuiteCreate,
                parameters);
        }

        public async Task<bool> ExistsAsync(
            string testSuiteName,
            string version)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteName",
                    testSuiteName),

                new SqlParameter(
                    "@Version",
                    version)
            };

            return await _db.ExecuteScalarAsync<bool>(
                SqlDbConstants.TestSuiteExists,
                parameters);
        }
    }
}

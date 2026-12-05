using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class TestSuiteRepository : ITestSuiteRepository
    {
        private readonly SqlDataAccessHelper _db;

        public TestSuiteRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<IEnumerable<TestSuiteModel>> GetAllAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.TestSuiteGetAll,
                null,
                reader => new TestSuiteModel
                {
                    TestSuiteId = reader.GetInt32(reader.GetOrdinal("TestSuiteId")),
                    TestSuiteName = reader.GetString(reader.GetOrdinal("TestSuiteName")),
                    Version = reader.GetString(reader.GetOrdinal("Version")),

                    ReleaseNotes = reader.IsDBNull(reader.GetOrdinal("ReleaseNotes"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("ReleaseNotes")),

                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    IsExtracted = reader.GetBoolean(reader.GetOrdinal("IsExtracted")),

                    UploadDate = reader.GetDateTime(reader.GetOrdinal("UploadDate")),

                    ApprovedDate = reader.IsDBNull(reader.GetOrdinal("ApprovedDate"))
                        ? (DateTime?)null
                        : reader.GetDateTime(reader.GetOrdinal("ApprovedDate")),

                    UploadedBy = reader.IsDBNull(reader.GetOrdinal("UploadedBy"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("UploadedBy")),

                    ApprovedBy = reader.IsDBNull(reader.GetOrdinal("ApprovedBy"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("ApprovedBy")),
                    TestCaseCount = reader.GetInt32(reader.GetOrdinal("TestCaseCount"))
                });
        }

        public async Task<TestSuiteModel?> GetByIdAsync(int testSuiteId)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestSuiteId", testSuiteId)
            };

            var result = await _db.ExecuteReaderAsync(
                SqlDbConstants.TestSuiteGetById,
                parameters,
                reader => new TestSuiteModel
                {
                    TestSuiteId = reader.GetInt32(reader.GetOrdinal("TestSuiteId")),
                    TestSuiteName = reader.GetString(reader.GetOrdinal("TestSuiteName")),
                    Version = reader.GetString(reader.GetOrdinal("Version")),
                    DocumentId = reader.GetInt32(reader.GetOrdinal("DocumentId")),
                    Status = reader.GetString(reader.GetOrdinal("Status")),
                    IsExtracted = reader.GetBoolean(reader.GetOrdinal("IsExtracted")),
                    CreatedDateTime = reader.GetDateTime(reader.GetOrdinal("CreatedDateTime"))
                });

            return result.FirstOrDefault();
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
                new SqlParameter("@TestSuiteName", testSuiteName),
                new SqlParameter("@Version", version),
                new SqlParameter("@ReleaseNotes", (object?)releaseNotes ?? DBNull.Value),
                new SqlParameter("@CreatedBy", createdBy),
                new SqlParameter("@IsDeleted", false),
                new SqlParameter("@DocumentId", documentId)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.TestSuiteCreate,
                parameters);
        }

        public async Task ApproveAsync(
            int testSuiteId,
            Guid approvedBy)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestSuiteId", testSuiteId),
                new SqlParameter("@ApprovedBy", approvedBy)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteApprove,
                parameters);
        }

        public async Task RejectAsync(
            int testSuiteId,
            Guid rejectedBy)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestSuiteId", testSuiteId),
                new SqlParameter("@RejectedBy", rejectedBy)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteReject,
                parameters);
        }

        public async Task DeleteAsync(
            int testSuiteId)
        {
            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteDelete,
                new[]
                {
            new SqlParameter(
                "@TestSuiteId",
                testSuiteId)
                });
        }

        public async Task UpdateReleaseNotesAsync(
            int testSuiteId,
            string releaseNotes)
        {
            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.TestSuiteUpdateReleaseNotes,
                new[]
                {
            new SqlParameter("@TestSuiteId", testSuiteId),
            new SqlParameter("@ReleaseNotes", releaseNotes)
                });
        }

        public async Task<IEnumerable<TestCaseTypeModel>> GetStatusesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.TestCaseTypeGetAll,
                [],
                reader => new TestCaseTypeModel
                {
                    TestCaseTypeId =
                        reader.GetInt32(
                            reader.GetOrdinal(
                                "TestCaseTypeId")),

                    TestCaseTypeName =
                        reader.GetNullableString(
                            "TestCaseTypeName") ?? string.Empty
                });
        }
    }
}
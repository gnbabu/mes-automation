using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;

using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class TestCaseRepository
        : ITestCaseRepository
    {
        private readonly SqlDataAccessHelper _db;

        public TestCaseRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<IEnumerable<TestCaseModelNew>>
            GetAllAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.TestCaseGetAll,
                null,
                MapTestCase);
        }

        public async Task<TestCaseModelNew?>
            GetByIdAsync(
                string testCaseId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestCaseId",
                    testCaseId)
            };

            var result =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants.TestCaseGetById,
                    parameters,
                    MapTestCase);

            return result.FirstOrDefault();
        }

        public async Task<IEnumerable<TestCaseModelNew>>
            GetByTestSuiteAsync(
                int testSuiteId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@TestSuiteId",
                    testSuiteId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.TestCaseGetByTestSuite,
                parameters,
                MapTestCase);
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
                        "TestCaseDescription") ?? string.Empty,

                EntryMethod =
                    reader.GetNullableString(
                        "EntryMethod") ?? string.Empty,

                DisplayOrder =
                    reader.GetNullableInt(
                        "DisplayOrder") ?? 0,

                IsActive =
                    reader.GetBoolean(
                        reader.GetOrdinal("IsActive")),

                EstimatedDurationSeconds =
                    reader.GetNullableInt(
                        "EstimatedDurationSeconds"),

                CreatedDateTime =
                    reader.GetDateTime(
                        reader.GetOrdinal("CreatedDateTime")),

                CreatedBy =
                    reader.GetGuid(
                        reader.GetOrdinal("CreatedBy"))
            };
        }
    }
}
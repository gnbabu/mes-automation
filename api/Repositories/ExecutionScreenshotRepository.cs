using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AutomationAPI.Repositories
{
    public class ExecutionScreenshotRepository
        : IExecutionScreenshotRepository
    {
        private readonly SqlDataAccessHelper _db;

        public ExecutionScreenshotRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<int> InsertAsync(
            ExecutionScreenshot screenshot)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionId",
                    SqlDbType.Int)
                {
                    Value = screenshot.ExecutionId
                },

                new SqlParameter(
                    "@ExecutionTestCaseId",
                    SqlDbType.Int)
                {
                    Value = (object?)screenshot.ExecutionTestCaseId
                        ?? DBNull.Value
                },

                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = screenshot.TestCaseAssignmentId
                },

                new SqlParameter(
                    "@WorkflowLeaseToken",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = (object?)screenshot.WorkflowLeaseToken
                        ?? DBNull.Value
                },

                new SqlParameter(
                    "@TestCaseExecutionLogId",
                    SqlDbType.BigInt)
                {
                    Value =
                        (object?)
                        screenshot.TestCaseExecutionLogId
                        ?? DBNull.Value
                },

                new SqlParameter(
                    "@DocumentId",
                    SqlDbType.Int)
                {
                    Value =
                        screenshot.DocumentId
                },

                new SqlParameter(
                    "@Caption",
                    SqlDbType.NVarChar,
                    500)
                {
                    Value =
                        (object?)
                        screenshot.Caption
                        ?? DBNull.Value
                }
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants
                    .InsertExecutionScreenshot,
                parameters);
        }

        public async Task<bool> ValidateExecutionContextAsync(
            int executionId,
            int testCaseAssignmentId,
            int? executionTestCaseId,
            Guid? workflowLeaseToken,
            long? testCaseExecutionLogId)
        {
            if (executionId <= 0 || testCaseAssignmentId <= 0)
            {
                return false;
            }

            if (executionTestCaseId.HasValue &&
                executionTestCaseId.Value <= 0)
            {
                return false;
            }

            if (workflowLeaseToken.HasValue &&
                workflowLeaseToken.Value == Guid.Empty)
            {
                return false;
            }

            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionId",
                    SqlDbType.Int)
                {
                    Value = executionId
                },

                new SqlParameter(
                    "@TestCaseAssignmentId",
                    SqlDbType.Int)
                {
                    Value = testCaseAssignmentId
                },

                new SqlParameter(
                    "@ExecutionTestCaseId",
                    SqlDbType.Int)
                {
                    Value = (object?)executionTestCaseId
                        ?? DBNull.Value
                },

                new SqlParameter(
                    "@WorkflowLeaseToken",
                    SqlDbType.UniqueIdentifier)
                {
                    Value = (object?)workflowLeaseToken
                        ?? DBNull.Value
                },

                new SqlParameter(
                    "@TestCaseExecutionLogId",
                    SqlDbType.BigInt)
                {
                    Value = (object?)testCaseExecutionLogId
                        ?? DBNull.Value
                }
            };

            return await _db.ExecuteScalarAsync<bool>(
                "aut.usp_ExecutionScreenshot_ValidateContext",
                parameters);
        }

        public async Task<IEnumerable<ExecutionScreenshot>> GetByExecutionAsync(
            int executionId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionId",
                    SqlDbType.Int)
                {
                    Value =
                        executionId
                }
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants
                    .GetExecutionScreenshots,
                parameters,
                MapScreenshot);
        }

        public async Task<ExecutionScreenshot?>
            GetByIdAsync(
                int executionScreenshotId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionScreenshotId",
                    SqlDbType.Int)
                {
                    Value =
                        executionScreenshotId
                }
            };

            var results =
                await _db.ExecuteReaderAsync(
                    SqlDbConstants
                        .GetExecutionScreenshotById,
                    parameters,
                    MapScreenshot);

            return results.FirstOrDefault();
        }

        private static ExecutionScreenshot
            MapScreenshot(
                SqlDataReader reader)
        {
            return new ExecutionScreenshot
            {
                ExecutionScreenshotId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionScreenshotId")),

                ExecutionId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionId")),

                                ExecutionTestCaseId =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "ExecutionTestCaseId"))
                        ? null
                        : reader.GetInt32(
                            reader.GetOrdinal(
                                "ExecutionTestCaseId")),

                                TestCaseAssignmentId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "TestCaseAssignmentId")),

                TestCaseExecutionLogId =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "TestCaseExecutionLogId"))
                        ? null
                        : reader.GetInt64(
                            reader.GetOrdinal(
                                "TestCaseExecutionLogId")),

                DocumentId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "DocumentId")),

                Caption =
                    reader.IsDBNull(
                        reader.GetOrdinal(
                            "Caption"))
                        ? null
                        : reader.GetString(
                            reader.GetOrdinal(
                                "Caption")),

                IsActive =
                    reader.GetBoolean(
                        reader.GetOrdinal(
                            "IsActive")),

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
    }
}
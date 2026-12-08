using System.Data;
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class ExecutionVideoRepository : IExecutionVideoRepository
    {
        private readonly SqlDataAccessHelper _sqlDataAccessHelper;

        public ExecutionVideoRepository(
            SqlDataAccessHelper sqlDataAccessHelper)
        {
            _sqlDataAccessHelper = sqlDataAccessHelper;
        }

        public async Task<int> InsertAsync(ExecutionVideo video)
        {
            ArgumentNullException.ThrowIfNull(video);

            var parameters = new[]
            {
                new SqlParameter("@ExecutionId", SqlDbType.Int)
                {
                    Value = video.ExecutionId
                },

                new SqlParameter("@TestCaseAssignmentId", SqlDbType.Int)
                {
                    Value = video.TestCaseAssignmentId
                },

                new SqlParameter("@LoginUserId", SqlDbType.Int)
                {
                    Value = video.LoginUserId
                },

                new SqlParameter("@DocumentId", SqlDbType.Int)
                {
                    Value = video.DocumentId
                },

                new SqlParameter("@TestCaseExecutionLogId", SqlDbType.BigInt)
                {
                    Value = (object?)video.TestCaseExecutionLogId
                        ?? DBNull.Value
                },

                new SqlParameter("@Caption", SqlDbType.NVarChar, 500)
                {
                    Value = (object?)video.Caption
                        ?? DBNull.Value
                },

                new SqlParameter("@CreatedBy", SqlDbType.UniqueIdentifier)
                {
                    Value = (object?)video.CreatedBy
                        ?? DBNull.Value
                }
            };

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    "aut.usp_ExecutionVideoInsert",
                    parameters,
                    reader => reader.GetInt32(
                        reader.GetOrdinal("ExecutionVideoId")));

            return result.FirstOrDefault();
        }

        public async Task<ExecutionVideoContentDto?> GetContentAsync(
            int executionVideoId,
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionVideoId",
                    SqlDbType.Int)
                {
                    Value = executionVideoId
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

            var result = await _sqlDataAccessHelper.ExecuteReaderAsync(
                "aut.usp_ExecutionVideoContentGet",
                parameters,
                reader => new ExecutionVideoContentDto
                {
                    ExecutionVideoId =
                        reader.GetInt32("ExecutionVideoId"),

                    ExecutionId =
                        reader.GetInt32("ExecutionId"),

                    TestCaseAssignmentId =
                        reader.GetInt32("TestCaseAssignmentId"),

                    LoginUserId =
                        reader.GetInt32("LoginUserId"),

                    TestCaseExecutionLogId =
                        reader.GetNullableInt64("TestCaseExecutionLogId"),

                    Caption =
                        reader.GetNullableString("Caption"),

                    DocumentId =
                        reader.GetInt32("DocumentId"),

                    OriginalFileName =
                        reader.GetNullableString("OriginalFileName")
                        ?? string.Empty,

                    StorageProvider =
                        reader.GetNullableString("StorageProvider")
                        ?? string.Empty,

                    StoragePath =
                        reader.GetNullableString("StoragePath")
                        ?? string.Empty,

                    BucketName =
                        reader.GetNullableString("BucketName")
                        ?? string.Empty,

                    VersionId =
                        reader.GetNullableString("VersionId"),

                    FileSizeBytes =
                        reader.GetInt64("FileSizeBytes"),

                    ContentType =
                        reader.GetNullableString("ContentType")
                        ?? "video/mp4"
                });

            return result.FirstOrDefault();
        }

        public async Task<IReadOnlyList<ExecutionVideoListDto>> GetByExecutionIdAsync(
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

            var result =
                await _sqlDataAccessHelper.ExecuteReaderAsync(
                    "aut.usp_ExecutionVideoListByExecutionGet",
                    parameters,
                    reader => new ExecutionVideoListDto
                    {
                        ExecutionVideoId =
                            reader.GetInt32("ExecutionVideoId"),

                        ExecutionId =
                            reader.GetInt32("ExecutionId"),

                        TestCaseAssignmentId =
                            reader.GetInt32("TestCaseAssignmentId"),

                        LoginUserId =
                            reader.GetInt32("LoginUserId"),

                        TestCaseExecutionLogId =
                            reader.GetNullableInt64("TestCaseExecutionLogId"),

                        Caption =
                            reader.GetNullableString("Caption"),

                        DocumentId =
                            reader.GetInt32("DocumentId"),

                        FileName =
                            reader.GetNullableString("FileName")
                            ?? string.Empty,

                        FileSizeBytes =
                            reader.GetInt64("FileSizeBytes"),

                        CreatedOn =
                            reader.GetDateTime(
                                reader.GetOrdinal("CreatedOn"))
                    });

            return result.ToList();
        }

        public async Task<int> GetCountByExecutionIdAsync(
            int executionId,
            Guid userId,
            bool canViewAll)
        {
            var parameters = new[]
            {
                new SqlParameter("@ExecutionId", SqlDbType.Int)
                {
                    Value = executionId
                },
                new SqlParameter("@UserId", SqlDbType.UniqueIdentifier)
                {
                    Value = userId
                },
                new SqlParameter("@CanViewAll", SqlDbType.Bit)
                {
                    Value = canViewAll
                }
            };

            var result = await _sqlDataAccessHelper.ExecuteReaderAsync(
                "aut.usp_ExecutionVideoGetCount",
                parameters,
                reader => reader.GetInt32(
                    reader.GetOrdinal("Count")));

            return result.FirstOrDefault();
        }
    }
}
using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class ActivityLogRepository : IActivityLogRepository
    {
        private readonly SqlDataAccessHelper _db;

        public ActivityLogRepository(SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<int> InsertAsync(
            string entityType,
            int? entityId,
            string entityName,
            string action,
            Guid? userId,
            string userName,
            string? details,
            Guid? createdBy)
        {
            var parameters = new[]
            {
                new SqlParameter("@EntityType", entityType),
                new SqlParameter(
                    "@EntityId",
                    (object?)entityId ?? DBNull.Value),
                new SqlParameter("@EntityName", entityName),
                new SqlParameter("@Action", action),
                new SqlParameter(
                    "@UserId",
                    (object?)userId ?? DBNull.Value),
                new SqlParameter("@UserName", userName),
                new SqlParameter(
                    "@Details",
                    (object?)details ?? DBNull.Value),
                new SqlParameter(
                    "@CreatedBy",
                    (object?)createdBy ?? DBNull.Value)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.ActivityLogInsert,
                parameters);
        }

        public async Task<ActivityLogPagedResult> GetPagedAsync(
            ActivityLogFilter filter)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@EntityType",
                    (object?)filter.EntityType ?? DBNull.Value),
                new SqlParameter(
                    "@EntityId",
                    (object?)filter.EntityId ?? DBNull.Value),
                new SqlParameter(
                    "@UserId",
                    (object?)filter.UserId ?? DBNull.Value),
                new SqlParameter(
                    "@Action",
                    (object?)filter.Action ?? DBNull.Value),
                new SqlParameter(
                    "@FromDate",
                    (object?)filter.FromDate ?? DBNull.Value),
                new SqlParameter(
                    "@ToDate",
                    (object?)filter.ToDate ?? DBNull.Value),
                new SqlParameter("@PageNumber", filter.PageNumber),
                new SqlParameter("@PageSize", filter.PageSize)
            };

            var totalCount = 0;

            var items = await _db.ExecuteReaderAsync(
                SqlDbConstants.ActivityLogGetPaged,
                parameters,
                reader =>
                {
                    totalCount = reader.GetInt32(
                        reader.GetOrdinal("TotalCount"));

                    return new ActivityLogModel
                    {
                        ActivityLogId = reader.GetInt32(
                            reader.GetOrdinal("ActivityLogId")),

                        EntityType =
                            reader.GetNullableString("EntityType")
                            ?? string.Empty,

                        EntityId =
                            reader.GetNullableInt("EntityId"),

                        EntityName =
                            reader.GetNullableString("EntityName")
                            ?? string.Empty,

                        Action =
                            reader.GetNullableString("Action")
                            ?? string.Empty,

                        UserId =
                            reader.GetNullableGuid("UserId"),

                        UserName =
                            reader.GetNullableString("UserName")
                            ?? string.Empty,

                        Details =
                            reader.GetNullableString("Details"),

                        CreatedOn =
                            reader.GetDateTime(
                                reader.GetOrdinal("CreatedOn")),

                        CreatedBy =
                            reader.GetNullableGuid("CreatedBy"),

                        LastModifiedOn =
                            reader.GetNullableDateTime(
                                "LastModifiedOn"),

                        LastModifiedBy =
                            reader.GetNullableGuid(
                                "LastModifiedBy")
                    };
                });

            return new ActivityLogPagedResult
            {
                Items = items,
                TotalCount = totalCount
            };
        }

        public async Task<IEnumerable<string>>
            GetDistinctEntityTypesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.ActivityLogGetDistinctEntityTypes,
                null,
                reader =>
                    reader.GetNullableString("EntityType")
                    ?? string.Empty);
        }
    }
}
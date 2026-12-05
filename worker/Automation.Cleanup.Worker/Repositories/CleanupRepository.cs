using Automation.Cleanup.Worker.Helpers;
using Automation.Cleanup.Worker.Interfaces;
using Automation.Cleanup.Worker.Models;

using Microsoft.Data.SqlClient;

using Shared.Helpers;

namespace Automation.Cleanup.Worker.Repositories
{
    public class CleanupRepository : ICleanupRepository
    {
        private readonly SqlDataAccessHelper _db;

        public CleanupRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<IEnumerable<CleanupRuleModel>>
            GetActiveRulesAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.CleanupRuleGetActive,
                null,
                reader => new CleanupRuleModel
                {
                    CleanupRuleId =
                        reader.GetInt32(
                            reader.GetOrdinal("CleanupRuleId")),

                    RuleName =
                        reader.GetString(
                            reader.GetOrdinal("RuleName")),

                    CleanupType =
                        reader.GetString(
                            reader.GetOrdinal("CleanupType")),

                    TargetPath =
                        reader.IsDBNull(
                            reader.GetOrdinal("TargetPath"))
                            ? string.Empty
                            : reader.GetString(
                                reader.GetOrdinal("TargetPath")),

                    RetentionDays =
                        reader.GetInt32(
                            reader.GetOrdinal("RetentionDays")),

                    ScheduleFrequencyId =
                        reader.GetInt32(
                            reader.GetOrdinal("ScheduleFrequencyId")),

                    FrequencyCode =
                        reader.GetString(
                            reader.GetOrdinal("FrequencyCode")),

                    FrequencyInterval =
                        reader.GetInt32(
                            reader.GetOrdinal("FrequencyInterval")),

                    LastRunDateTime =
                        reader.IsDBNull(
                            reader.GetOrdinal("LastRunDateTime"))
                            ? null
                            : reader.GetDateTime(
                                reader.GetOrdinal("LastRunDateTime")),

                    NextRunDateTime =
                        reader.IsDBNull(
                            reader.GetOrdinal("NextRunDateTime"))
                            ? null
                            : reader.GetDateTime(
                                reader.GetOrdinal("NextRunDateTime")),

                    IsActive =
                        reader.GetBoolean(
                            reader.GetOrdinal("IsActive"))
                });
        }

        public async Task UpdateExecutionAsync(
            int cleanupRuleId,
            DateTime nextRunDateTime)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@CleanupRuleId",
                    cleanupRuleId),

                new SqlParameter(
                    "@NextRunDateTime",
                    nextRunDateTime)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.CleanupRuleUpdateExecution,
                parameters);
        }
    }
}
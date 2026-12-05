using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using AutomationAPI.Repositories.SQL;
using Microsoft.AspNetCore.Connections;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AutomationAPI.Repositories
{
    public class RecurringScheduleRepository : IRecurringScheduleRepository
    {
        private readonly SqlDataAccessHelper _db;

        public RecurringScheduleRepository(SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task<int> CreateAsync(
            int executionTypeId,
            int targetId,
            int environmentId,
            string recurrenceType,
            string? daysOfWeek,
            int? dayOfMonth,
            int? intervalValue,
            int? intervalUnitId,
            TimeSpan timeOfDay,
            string browser,
            DateTime? endDate,
            string? notes,
            bool notifyOnFailure,
            bool notifyOnCompletion,
            bool notifyOnStart,
            DateTime nextRunDate,
            Guid createdBy)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionTypeId",
                    executionTypeId),

                new SqlParameter(
                    "@TargetId",
                    targetId),

                new SqlParameter(
                    "@EnvironmentId",
                    environmentId),

                new SqlParameter(
                    "@RecurrenceType",
                    recurrenceType),

                new SqlParameter(
                    "@DaysOfWeek",
                    (object?)daysOfWeek ??
                    DBNull.Value),

                new SqlParameter(
                    "@DayOfMonth",
                    (object?)dayOfMonth ??
                    DBNull.Value),

                new SqlParameter(
                    "@IntervalValue",
                    (object?)intervalValue ??
                    DBNull.Value),

                new SqlParameter(
                    "@IntervalUnitId",
                    (object?)intervalUnitId ??
                    DBNull.Value),

                new SqlParameter(
                    "@TimeOfDay",
                    timeOfDay),

                new SqlParameter(
                    "@Browser",
                    browser),

                new SqlParameter(
                    "@EndDate",
                    (object?)endDate ??
                    DBNull.Value),

                new SqlParameter(
                    "@Notes",
                    (object?)notes ??
                    DBNull.Value),

                new SqlParameter(
                    "@NotifyOnFailure",
                    notifyOnFailure),

                new SqlParameter(
                    "@NotifyOnCompletion",
                    notifyOnCompletion),

                new SqlParameter(
                    "@NotifyOnStart",
                    notifyOnStart),

                new SqlParameter(
                    "@NextRunDate",
                    nextRunDate),

                new SqlParameter(
                    "@CreatedBy",
                    createdBy)
            };

            return await _db.ExecuteScalarAsync<int>(
                SqlDbConstants.RecurringScheduleCreate,
                parameters);
        }

        public async Task<IEnumerable<RecurringScheduleModel>> GetAllAsync()
        {
            return await _db.ExecuteReaderAsync(SqlDbConstants.RecurringScheduleGetAll, [], MapRecurringSchedule);
        }

        public async Task<RecurringScheduleModel> GetByIdAsync(int recurringScheduleId)
        {
            var parameters = new[] { new SqlParameter("@ExecutionScheduleId", recurringScheduleId) };
            var result = await _db.ExecuteReaderAsync(SqlDbConstants.RecurringScheduleGetById, parameters, MapExecutionScheduleById);
            return result.FirstOrDefault();
        }

        public async Task<ExecutionScheduleCheckIfExistsModelResponse> CheckExecutionScheduleExistsById(int execScheduleId)
        {
            var parameters = new[] { new SqlParameter("@ExecutionScheduleId", execScheduleId) };
            var result = await _db.ExecuteReaderAsync(SqlDbConstants.CheckExecutionScheduleExistsById, parameters, MapExecutionSchedule);
            return result.FirstOrDefault();
        }

        public async Task UpdateAsync(
            int executionScheduleId,
            int? environmentId,
            string recurrenceType,
            string? daysOfWeek,
            int? dayOfMonth,
            int? intervalValue,
            int? intervalUnitId,
            TimeSpan timeOfDay,
            string browser,
            DateTime? endDate,
            string? notes,
            bool notifyOnFailure,
            bool notifyOnCompletion,
            bool notifyOnStart,
            DateTime nextRunDate,
            Guid modifiedBy)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionScheduleId",
                    executionScheduleId),

                new SqlParameter(
                    "@EnvironmentId",
                    (object?)environmentId ??
                    DBNull.Value),

                new SqlParameter(
                    "@RecurrenceType",
                    recurrenceType),

                new SqlParameter(
                    "@DaysOfWeek",
                    (object?)daysOfWeek ??
                    DBNull.Value),

                new SqlParameter(
                    "@DayOfMonth",
                    (object?)dayOfMonth ??
                    DBNull.Value),

                new SqlParameter(
                    "@IntervalValue",
                    (object?)intervalValue ??
                    DBNull.Value),

                new SqlParameter(
                    "@IntervalUnitId",
                    (object?)intervalUnitId ??
                    DBNull.Value),

                new SqlParameter(
                    "@TimeOfDay",
                    timeOfDay),

                new SqlParameter(
                    "@Browser",
                    browser),

                new SqlParameter(
                    "@EndDateTime",
                    (object?)endDate ??
                    DBNull.Value),

                new SqlParameter(
                    "@NextRunDateTime",
                    nextRunDate),

                new SqlParameter(
                    "@Notes",
                    (object?)notes ??
                    DBNull.Value),

                new SqlParameter(
                    "@NotifyOnFailure",
                    notifyOnFailure),

                new SqlParameter(
                    "@NotifyOnCompletion",
                    notifyOnCompletion),

                new SqlParameter(
                    "@NotifyOnStart",
                    notifyOnStart),

                new SqlParameter(
                    "@ModifiedBy",
                    modifiedBy)
            };

            await _db.ExecuteNonQueryAsync(
                SqlDbConstants.RecurringScheduleUpdate,
                parameters);
        }

        private static ExecutionScheduleCheckIfExistsModelResponse MapExecutionSchedule(SqlDataReader reader) =>
            new ExecutionScheduleCheckIfExistsModelResponse
            {
                ExecutionScheduleId = reader.GetInt32(reader.GetOrdinal("ExecutionScheduleId"))
            };

        private static RecurringScheduleModel MapExecutionScheduleById(
            SqlDataReader reader)
        {
            return new RecurringScheduleModel
            {
                ExecutionScheduleId =
                    reader.GetInt32(
                        reader.GetOrdinal("ExecutionScheduleId")),

                ExecutionTypeId =
                    reader.GetInt32(
                        reader.GetOrdinal("ExecutionTypeId")),

                ExecutionTypeName =
                    reader.GetNullableString("ExecutionTypeName")
                    ?? string.Empty,

                EntityId =
                    reader.GetInt32(
                        reader.GetOrdinal("EntityId")),

                EntityName =
                    reader.GetNullableString(
                        "EntityName"),

                                DaysOfWeek =
                    reader.GetNullableString(
                        "DaysOfWeek"),

                                DayOfMonth =
                    reader.GetNullableInt(
                        "DayOfMonth"),

                                IntervalValue =
                    reader.GetNullableInt(
                        "IntervalValue"),

                                IntervalUnitId =
                    reader.GetNullableInt(
                        "IntervalUnitId"),

                                IntervalUnitName =
                    reader.GetNullableString(
                        "IntervalUnitName"),

                                TimeOfDay =
                    reader.IsDBNull(
                        reader.GetOrdinal("TimeOfDay"))
                            ? null
                            : reader.GetFieldValue<TimeSpan>(
                                reader.GetOrdinal("TimeOfDay")),

                EnvironmentId =
                    reader.GetNullableInt("EnvironmentId"),

                EnvironmentName =
                    reader.GetNullableString("EnvironmentName")
                    ?? string.Empty,

                ScheduleTypeId =
                    reader.GetInt32(
                        reader.GetOrdinal("ScheduleTypeId")),

                ScheduleTypeName =
                    reader.GetNullableString("ScheduleTypeName")
                    ?? string.Empty,

                Browser =
                    reader.GetNullableString("Browser")
                    ?? string.Empty,

                StartDateTime =
                    reader.GetDateTime(
                        reader.GetOrdinal("StartDateTime")),

                EndDateTime =
                    reader.GetNullableDateTime(
                        "EndDateTime"),

                LastRunDateTime =
                    reader.GetNullableDateTime(
                        "LastRunDateTime"),

                NextRunDateTime =
                    reader.GetDateTime(
                        reader.GetOrdinal("NextRunDateTime")),

                IsActive =
                    reader.GetBoolean(
                        reader.GetOrdinal("IsActive")),

                Notes =
                    reader.GetNullableString("Notes"),

                NotifyOnFailure =
                    reader.GetBoolean(
                        reader.GetOrdinal("NotifyOnFailure")),

                NotifyOnCompletion =
                    reader.GetBoolean(
                        reader.GetOrdinal("NotifyOnCompletion")),

                NotifyOnStart =
                    reader.GetBoolean(
                        reader.GetOrdinal("NotifyOnStart")),

                CreatedBy =
                    reader.GetGuid(
                        reader.GetOrdinal("CreatedBy")),

                UserName =
                    reader.GetNullableString("UserName"),

                CreatedDateTime =
                    reader.GetDateTime(
                        reader.GetOrdinal("CreatedDateTime")),

                ModifiedBy =
                    reader.IsDBNull(
                        reader.GetOrdinal("ModifiedBy"))
                            ? null
                            : reader.GetGuid(
                                reader.GetOrdinal("ModifiedBy")),

                ModifiedDateTime =
                    reader.GetNullableDateTime(
                        "ModifiedDateTime")
            };
        }

        private static RecurringScheduleModel MapRecurringSchedule(SqlDataReader reader) =>
            new RecurringScheduleModel
            {
                ExecutionScheduleId = reader.GetInt32(reader.GetOrdinal("ExecutionScheduleId")),

                ExecutionTypeId = reader.GetInt32(reader.GetOrdinal("ExecutionTypeId")),
                ExecutionTypeName = reader.GetNullableString("ExecutionTypeName") ?? string.Empty,

                EntityId = reader.GetInt32(reader.GetOrdinal("EntityId")),

                EnvironmentId = reader.GetNullableInt("EnvironmentId"),
                EnvironmentName = reader.GetNullableString("EnvironmentName") ?? string.Empty,

                ScheduleTypeId = reader.GetInt32(reader.GetOrdinal("ScheduleTypeId")),
                ScheduleTypeName = reader.GetNullableString("ScheduleTypeName") ?? string.Empty,

                Browser = reader.GetNullableString("Browser") ?? string.Empty,

                StartDateTime = reader.GetDateTime(reader.GetOrdinal("StartDateTime")),
                EndDateTime = reader.GetNullableDateTime("EndDateTime"),
                LastRunDateTime = reader.GetNullableDateTime("LastRunDateTime"),
                NextRunDateTime = reader.GetDateTime(reader.GetOrdinal("NextRunDateTime")),

                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),

                Notes = reader.GetNullableString("Notes"),

                NotifyOnFailure = reader.GetBoolean(reader.GetOrdinal("NotifyOnFailure")),
                NotifyOnCompletion = reader.GetBoolean(reader.GetOrdinal("NotifyOnCompletion")),
                NotifyOnStart = reader.GetBoolean(reader.GetOrdinal("NotifyOnStart")),

                CreatedBy = reader.GetGuid(reader.GetOrdinal("CreatedBy")),

                UserName = reader.GetNullableString("UserName"),
                CreatedDateTime = reader.GetDateTime(reader.GetOrdinal("CreatedDateTime")),

                ModifiedBy = reader.IsDBNull(reader.GetOrdinal("ModifiedBy"))
                    ? null
                    : reader.GetGuid(reader.GetOrdinal("ModifiedBy")),

                ModifiedDateTime = reader.GetNullableDateTime("ModifiedDateTime")
            };

        public async Task SetActiveAsync(int executionScheduleId, bool isActive)
        {
            var parameters = new[]
            {
                new SqlParameter("@ExecutionScheduleId", executionScheduleId),
                new SqlParameter("@IsActive", isActive)
            };
            await _db.ExecuteNonQueryAsync(SqlDbConstants.ExecutionScheduleSetActive, parameters);
        }

        public async Task DeleteAsync(int executionScheduleId)
        {
            var parameters = new[] { new SqlParameter("@ExecutionScheduleId", executionScheduleId) };
            await _db.ExecuteNonQueryAsync(SqlDbConstants.ExecutionScheduleDelete, parameters);
        }

        public async Task<IEnumerable<RecurringScheduleDueModel>> GetDueAsync(DateTime now)
        {
            var parameters = new[] { new SqlParameter("@Now", now) };
            return await _db.ExecuteReaderAsync(SqlDbConstants.RecurringScheduleGetDue, parameters, reader =>
                new RecurringScheduleDueModel
                {
                    RecurringScheduleId = reader.GetInt32(reader.GetOrdinal("RecurringScheduleId")),
                    AssignmentId = reader.GetInt32(reader.GetOrdinal("AssignmentId")),
                    AssignmentName = reader.GetNullableString("AssignmentName") ?? string.Empty,
                    ReleaseName = reader.GetNullableString("ReleaseName") ?? string.Empty,
                    ReleaseLifecycle = reader.GetNullableString("ReleaseLifecycle"),
                    RecurrenceType = reader.GetNullableString("RecurrenceType") ?? string.Empty,
                    DaysOfWeek = reader.GetNullableString("DaysOfWeek"),
                    DayOfMonth = reader.GetNullableInt("DayOfMonth"),
                    TimeOfDay = reader.GetFieldValue<TimeSpan>(reader.GetOrdinal("TimeOfDay")),
                    Browser = reader.GetNullableString("Browser") ?? string.Empty,
                    LoginUserId = reader.GetNullableInt("LoginUserId"),
                    EndDate = reader.GetNullableDateTime("EndDate")
                });
        }

        public async Task MarkRunAsync(int recurringScheduleId, DateTime? nextRunDate, bool isActive, string pausedReason = null)
        {
            var parameters = new[]
            {
                new SqlParameter("@RecurringScheduleId", recurringScheduleId),
                new SqlParameter("@NextRunDate", (object)nextRunDate ?? DBNull.Value),
                new SqlParameter("@IsActive", isActive),
                new SqlParameter("@PausedReason", (object)pausedReason ?? DBNull.Value)
            };
            await _db.ExecuteNonQueryAsync(SqlDbConstants.RecurringScheduleMarkRun, parameters);
        }

        public async Task<List<int>> GetEligibleTestCaseIdsAsync(int assignmentId)
        {
            var parameters = new[] { new SqlParameter("@AssignmentId", assignmentId) };
            var result = await _db.ExecuteReaderAsync(SqlDbConstants.RecurringScheduleGetEligibleTestCaseIds, parameters,
                reader => reader.GetInt32(reader.GetOrdinal("AssignmentTestCaseId")));
            return result.ToList();
        }

        public async Task<IEnumerable<AssignmentOptionModel>> GetAssignmentOptionsAsync()
        {
            return await _db.ExecuteReaderAsync(SqlDbConstants.RecurringScheduleGetAssignmentOptions, [], reader =>
                new AssignmentOptionModel
                {
                    AssignmentId = reader.GetInt32(reader.GetOrdinal("AssignmentId")),
                    AssignmentName = reader.GetNullableString("AssignmentName") ?? string.Empty,
                    Environment = reader.GetNullableString("Environment") ?? string.Empty,
                    EnvironmentId = reader.GetNullableInt("EnvironmentId"),
                    ReleaseId = reader.GetInt32(reader.GetOrdinal("ReleaseId")),
                    ReleaseName = reader.GetNullableString("ReleaseName") ?? string.Empty,
                    ReleaseLifecycle = reader.GetNullableString("ReleaseLifecycle") ?? string.Empty
                });
        }

        // Same aut.AssignmentTestCaseIdList structured-parameter pattern already used by
        // BulkScheduleAsync. An empty list is valid here (NoEligibleTestCases/Paused
        // firings) - the SP treats a zero-row table as "nothing to snapshot".
        public async Task AddRunHistoryAsync(int recurringScheduleId, string result, string detail, List<int> assignmentTestCaseIds)
        {
            var table = new DataTable();
            table.Columns.Add("AssignmentTestCaseId", typeof(int));
            (assignmentTestCaseIds ?? []).ForEach(id => table.Rows.Add(id));

            var parameters = new[]
            {
                new SqlParameter("@RecurringScheduleId", recurringScheduleId),
                new SqlParameter("@Result", result),
                new SqlParameter("@Detail", (object)detail ?? DBNull.Value),
                new SqlParameter("@AssignmentTestCaseIds", table)
                {
                    SqlDbType = SqlDbType.Structured,
                    TypeName = "aut.AssignmentTestCaseIdList"
                }
            };
            await _db.ExecuteScalarAsync<long>(SqlDbConstants.RecurringScheduleAddRunHistory, parameters);
        }

        public async Task ResolvePendingRunHistoryAsync()
        {
            await _db.ExecuteNonQueryAsync(SqlDbConstants.RecurringScheduleResolvePendingRunHistory, []);
        }

        public async Task<IEnumerable<RecurringScheduleRunHistoryModel>> GetRunHistoryAsync(int recurringScheduleId)
        {
            var parameters = new[] { new SqlParameter("@RecurringScheduleId", recurringScheduleId) };
            return await _db.ExecuteReaderAsync(SqlDbConstants.RecurringScheduleGetRunHistory, parameters, reader =>
                new RecurringScheduleRunHistoryModel
                {
                    RunHistoryId = reader.GetInt64(reader.GetOrdinal("RunHistoryId")),
                    RecurringScheduleId = reader.GetInt32(reader.GetOrdinal("RecurringScheduleId")),
                    RunDate = reader.GetDateTime(reader.GetOrdinal("RunDate")),
                    Result = reader.GetNullableString("Result") ?? string.Empty,
                    Detail = reader.GetNullableString("Detail"),
                    TestCasesQueuedCount = reader.GetInt32(reader.GetOrdinal("TestCasesQueuedCount")),
                    ResolutionStatus = reader.GetNullableString("ResolutionStatus") ?? string.Empty,
                    PassedCount = reader.GetNullableInt("PassedCount"),
                    FailedCount = reader.GetNullableInt("FailedCount"),
                    SkippedCount = reader.GetNullableInt("SkippedCount"),
                    ResolvedOn = reader.GetNullableDateTime("ResolvedOn")
                });
        }

        public async Task<IEnumerable<ExecutionTargetModel>> GetTargetsAsync(
            int executionTypeId)
        {
            var parameters = new[]
            {
                new SqlParameter("@ExecutionTypeId", executionTypeId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants.RecurringScheduleGetTargets,
                parameters,
                reader => new ExecutionTargetModel
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    Name = reader.GetNullableString("Name") ?? string.Empty
                });
        }

        public async Task<RecurringScheduleFilterOptionsModel>
            GetFilterOptionsAsync()
        {
            var result =
                new RecurringScheduleFilterOptionsModel();

            result.ExecutionTypes =
                (
                    await _db.ExecuteReaderAsync(
                        SqlDbConstants.RecurringScheduleGetFilterOptionsExecutionTypes,
                        [],
                        MapDropdownOption
                    )
                ).ToList();

            result.ReleaseOptions =
                (
                    await _db.ExecuteReaderAsync(
                        SqlDbConstants.RecurringScheduleGetFilterOptionsReleases,
                        [],
                        MapDropdownOption
                    )
                ).ToList();

            result.TestSuiteOptions =
                (
                    await _db.ExecuteReaderAsync(
                        SqlDbConstants.RecurringScheduleGetFilterOptionsTestSuites,
                        [],
                        MapDropdownOption
                    )
                ).ToList();

            result.EnvironmentOptions =
                (
                    await _db.ExecuteReaderAsync(
                        SqlDbConstants.RecurringScheduleGetFilterOptionsEnvironments,
                        [],
                        MapDropdownOption
                    )
                ).ToList();

            return result;
        }

        private static DropdownOptionModel MapDropdownOption(
            SqlDataReader reader)
        {
            return new DropdownOptionModel
            {
                Id = reader.GetInt32(
                    reader.GetOrdinal("Id")),

                Name = reader.GetNullableString("Name")
                    ?? string.Empty
            };
        }

        public async Task<IEnumerable<IntervalUnitModel>> GetIntervalUnitsAsync()
        {
            return await _db.ExecuteReaderAsync(
                SqlDbConstants.IntervalUnitGetAll,
                [],
                reader => new IntervalUnitModel
                {
                    IntervalUnitId =
                        reader.GetInt32(
                            reader.GetOrdinal(
                                "IntervalUnitId")),

                    IntervalUnitName =
                        reader.GetNullableString(
                            "IntervalUnitName")
                        ?? string.Empty
                });
        }

        public async Task<bool> IntervalUnitExistsAsync(int intervalUnitId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@IntervalUnitId",
                    intervalUnitId)
            };

            var result =
                await _db.ExecuteScalarAsync<int>(
                    SqlDbConstants.IntervalUnitExists,
                    parameters);

            return result == 1;
        }

        public async Task<string?> GetIntervalUnitNameAsync(int intervalUnitId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@IntervalUnitId",
                    intervalUnitId)
            };

            return await _db.ExecuteScalarAsync<string>(
                SqlDbConstants.IntervalUnitGetName,
                parameters);
        }

        public async Task<IEnumerable<RecurringScheduleExecutionHistoryModel>> GetExecutionHistoryAsync(
            int executionScheduleId)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@ExecutionScheduleId",
                    executionScheduleId)
            };

            return await _db.ExecuteReaderAsync(
                SqlDbConstants
                    .RecurringScheduleGetExecutionHistory,
                parameters,
                MapExecutionHistory);
        }

        private static RecurringScheduleExecutionHistoryModel MapExecutionHistory(SqlDataReader reader)
        {
            return new RecurringScheduleExecutionHistoryModel
            {
                ExecutionId =
                    reader.GetInt32(
                        reader.GetOrdinal("ExecutionId")),

                ExecutionScheduleId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionScheduleId")),

                ExecutionTypeId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionTypeId")),

                ExecutionTypeName =
                    reader.GetNullableString(
                        "ExecutionTypeName")
                    ?? string.Empty,

                EntityId =
                    reader.GetInt32(
                        reader.GetOrdinal("EntityId")),

                EntityName =
                    reader.GetNullableString(
                        "EntityName"),

                ExecutionStatusId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionStatusId")),

                ExecutionStatusName =
                    reader.GetNullableString(
                        "ExecutionStatusName")
                    ?? string.Empty,

                ExecutionModeId =
                    reader.GetInt32(
                        reader.GetOrdinal(
                            "ExecutionModeId")),

                ExecutionModeName =
                    reader.GetNullableString(
                        "ExecutionModeName")
                    ?? string.Empty,

                EnvironmentId =
                    reader.GetNullableInt(
                        "EnvironmentId"),

                EnvironmentName =
                    reader.GetNullableString(
                        "EnvironmentName"),

                Browser =
                    reader.GetNullableString(
                        "Browser"),

                ScheduledDateTime =
                    reader.GetNullableDateTime(
                        "ScheduledDateTime"),

                StartedDateTime =
                    reader.GetNullableDateTime(
                        "StartedDateTime"),

                CompletedDateTime =
                    reader.GetNullableDateTime(
                        "CompletedDateTime"),

                CreatedDateTime =
                    reader.GetDateTime(
                        reader.GetOrdinal(
                            "CreatedDateTime"))
            };
        }


    }
}

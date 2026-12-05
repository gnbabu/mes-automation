using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IRecurringScheduleRepository
    {

        Task<int> CreateAsync(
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
            Guid createdBy);

        Task UpdateAsync(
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
            Guid modifiedBy);

        Task<IEnumerable<RecurringScheduleModel>> GetAllAsync();

        Task<RecurringScheduleModel> GetByIdAsync(int recurringScheduleId);

        Task SetActiveAsync(int recurringScheduleId, bool isActive);
        Task DeleteAsync(int recurringScheduleId);
        Task<IEnumerable<RecurringScheduleDueModel>> GetDueAsync(DateTime now);
        Task MarkRunAsync(int recurringScheduleId, DateTime? nextRunDate, bool isActive, string pausedReason = null);
        Task<List<int>> GetEligibleTestCaseIdsAsync(int assignmentId);
        Task<IEnumerable<AssignmentOptionModel>> GetAssignmentOptionsAsync();
        Task AddRunHistoryAsync(int recurringScheduleId, string result, string detail, List<int> assignmentTestCaseIds);
        Task ResolvePendingRunHistoryAsync();
        Task<IEnumerable<RecurringScheduleRunHistoryModel>> GetRunHistoryAsync(int recurringScheduleId);
        Task<IEnumerable<ExecutionTargetModel>> GetTargetsAsync(int executionTypeId);
        Task<RecurringScheduleFilterOptionsModel> GetFilterOptionsAsync();
        Task<ExecutionScheduleCheckIfExistsModelResponse> CheckExecutionScheduleExistsById(int execScheduleId);

        Task<IEnumerable<IntervalUnitModel>> GetIntervalUnitsAsync();

        Task<bool> IntervalUnitExistsAsync(int intervalUnitId);

        Task<string?> GetIntervalUnitNameAsync(int intervalUnitId);

        Task<IEnumerable<RecurringScheduleExecutionHistoryModel>> GetExecutionHistoryAsync(int executionScheduleId);
    }
}

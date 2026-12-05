namespace AutomationAPI.Repositories.Models
{
    public class RecurringScheduleModel
    {
        public int ExecutionScheduleId { get; set; }

        public int ExecutionTypeId { get; set; }
        public string ExecutionTypeName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;

        public int EntityId { get; set; }
        public string EntityName { get; set; } = string.Empty;

        public int? EnvironmentId { get; set; }
        public string EnvironmentName { get; set; } = string.Empty;

        public int ScheduleTypeId { get; set; }
        public string ScheduleTypeName { get; set; } = string.Empty;

        public string Browser { get; set; } = string.Empty;

        public DateTime StartDateTime { get; set; }
        public DateTime? EndDateTime { get; set; }
        public DateTime? LastRunDateTime { get; set; }
        public DateTime NextRunDateTime { get; set; }

        public bool IsActive { get; set; }

        public string? Notes { get; set; }

        public bool NotifyOnFailure { get; set; }
        public bool NotifyOnCompletion { get; set; }
        public bool NotifyOnStart { get; set; }

        public Guid CreatedBy { get; set; }
        public DateTime CreatedDateTime { get; set; }

        public Guid? ModifiedBy { get; set; }
        public DateTime? ModifiedDateTime { get; set; }

        public string? DaysOfWeek { get; set; }

        public int? DayOfMonth { get; set; }

        public int? IntervalValue { get; set; }

        public int? IntervalUnitId { get; set; }

        public string? IntervalUnitName { get; set; }

        public TimeSpan? TimeOfDay { get; set; }

        public int? LoginUserId { get; set; }
    }

    public class ExecutionScheduleCheckIfExistsModelResponse
    {
        public int ExecutionScheduleId { get; set; }

    }

        // aut.RecurringScheduleRunHistory - one row per RecurringScheduleWorker firing
        // attempt. TestCasesQueuedCount/Passed/Failed/SkippedCount reflect a snapshot taken at
        // firing time (see aut.RecurringScheduleRunHistoryTestCase) so a later firing re-running
        // the same test case can't corrupt an earlier firing's recorded outcome.
        public class RecurringScheduleRunHistoryModel
    {
        public long RunHistoryId { get; set; }
        public int RecurringScheduleId { get; set; }
        public DateTime RunDate { get; set; }
        public string Result { get; set; }
        public string Detail { get; set; }
        public int TestCasesQueuedCount { get; set; }
        public string ResolutionStatus { get; set; }
        public int? PassedCount { get; set; }
        public int? FailedCount { get; set; }
        public int? SkippedCount { get; set; }
        public DateTime? ResolvedOn { get; set; }
    }

    public class RecurringScheduleDueModel
    {
        public int RecurringScheduleId { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentName { get; set; }
        public string ReleaseName { get; set; }
        public string ReleaseLifecycle { get; set; }
        public string RecurrenceType { get; set; }
        public string DaysOfWeek { get; set; }
        public int? DayOfMonth { get; set; }
        public TimeSpan TimeOfDay { get; set; }
        public string Browser { get; set; }
        public int? LoginUserId { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class AssignmentOptionModel
    {
        public int AssignmentId { get; set; }
        public string AssignmentName { get; set; }
        public string Environment { get; set; }
        public int? EnvironmentId { get; set; }
        public int ReleaseId { get; set; }
        public string ReleaseName { get; set; }
        public string ReleaseLifecycle { get; set; }
    }
}

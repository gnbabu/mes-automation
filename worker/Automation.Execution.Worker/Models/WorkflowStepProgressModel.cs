namespace Automation.Execution.Worker.Models
{
    public class WorkflowStepProgressModel
    {
        public int ReleaseWorkflowStepId { get; set; }
        public int StepOrder { get; set; }
        public string StepName { get; set; } = string.Empty;
        public string StepType { get; set; } = string.Empty;
        public string ExecutionMode { get; set; } = string.Empty;
        public string FailureBehavior { get; set; } = string.Empty;

        public int ExpectedCount { get; set; }
        public int CreatedCount { get; set; }
        public int QueuedCount { get; set; }
        public int InProgressCount { get; set; }
        public int CompletedCount { get; set; }
        public int FailedCount { get; set; }
        public int CancelledCount { get; set; }

        public bool IsNotStarted => CreatedCount == 0;

        public bool IsTerminal =>
            ExpectedCount > 0 &&
            CreatedCount == ExpectedCount &&
            QueuedCount == 0 &&
            InProgressCount == 0 &&
            CompletedCount + FailedCount + CancelledCount
                == ExpectedCount;

        public bool HasFailure =>
            FailedCount > 0 || CancelledCount > 0;
    }
}
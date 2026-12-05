namespace AutomationPortal.Models
{
    public class TestCaseAssignmentHistoryModel
    {
        public int AuditId { get; set; }

        public string Operation { get; set; } = string.Empty;

        public string OperationDisplay { get; set; } = string.Empty;

        public DateTime DateOfAction { get; set; }

        public int TestCaseAssignmentId { get; set; }

        public int ReleaseId { get; set; }

        public string ReleaseName { get; set; } = string.Empty;

        public int EnvironmentId { get; set; }

        public string EnvironmentName { get; set; } = string.Empty;

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; } = string.Empty;

        public int AssignmentStatusId { get; set; }

        public string AssignmentStatusName { get; set; } = string.Empty;

        public Guid? AssignedUserId { get; set; }

        public string AssignedUserName { get; set; } = string.Empty;

        public Guid? ChangedBy { get; set; }

        public string ChangedByName { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }
}
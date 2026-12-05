namespace AutomationAPI.Repositories.Models
{
    public class CurrentAssignmentModel
    {
        public int TestCaseAssignmentId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; }

        public string TestCaseDescription { get; set; }

        public string AssignedUserName { get; set; }

        public string AssignmentStatusName { get; set; }

        public DateTime CreatedDateTime { get; set; }
        public Guid AssignedUserId { get; set; }

        public Boolean IsActive { get; set; }

        public DateTime? ModifiedDateTime { get; set; }
    }
}

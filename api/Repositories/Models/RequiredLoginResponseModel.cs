namespace AutomationAPI.Repositories.Models
{
    public class RequiredLoginResponseModel
    {
        public int TestCaseAssignmentId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; }
            = string.Empty;

        public int RequiredLoginCount { get; set; }

        public int AssignedLoginCount { get; set; }

        public int RemainingLoginCount { get; set; }

        public bool IsComplete { get; set; }

        public List<RequiredLoginAssignmentModel> RequiredLogins
        { get; set; } = new();
    }

    public class RequiredLoginAssignmentModel
    {
        public string Alias { get; set; } = string.Empty;

        public int? LoginUserId { get; set; }

        public string? UserName { get; set; }

        public string? UserRole { get; set; }

        public bool IsAssigned { get; set; }
    }
}
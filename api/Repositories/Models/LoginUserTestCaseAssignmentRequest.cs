using System.ComponentModel.DataAnnotations;

namespace AutomationAPI.Repositories.Models
{
    public class LoginUserTestCaseAssignmentRequest
    {
        [Range(1, int.MaxValue)]
        public int LoginUserId { get; set; }

        [Range(1, int.MaxValue)]
        public int EnvironmentId { get; set; }

        [Range(1, int.MaxValue)]
        public int ReleaseId { get; set; }

        /*
         * Assignment rows that should include the
         * selected credential.
         */
        public List<int> AssignmentTestCaseIds { get; set; } =
            [];

        /*
         * Subset of AssignmentTestCaseIds where this
         * credential should be the primary credential.
         */
        public List<int> PrimaryAssignmentTestCaseIds
        {
            get;
            set;
        } = [];
    }
}
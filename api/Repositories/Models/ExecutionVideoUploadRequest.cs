using Microsoft.AspNetCore.Http;

namespace AutomationAPI.Repositories.Models
{
    public class ExecutionVideoUploadRequest
    {
        public int ExecutionId { get; set; }

        public int LoginUserId { get; set; }

        public IFormFile File { get; set; } = null!;
        public int TestCaseAssignmentId { get; set; }
    }
}
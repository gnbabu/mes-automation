using Microsoft.AspNetCore.Http;

namespace AutomationAPI.Repositories.Models
{
    public class TestDataPoolUploadRequest
    {
        public int TestCaseAssignmentId { get; set; }

        public int EnvironmentId { get; set; }

        public string PoolCode { get; set; } = "";

        public IFormFile? File { get; set; }
    }
}
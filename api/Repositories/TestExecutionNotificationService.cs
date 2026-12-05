using AutomationAPI.Repositories.Helpers;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.SQL;
using Microsoft.Data.SqlClient;

namespace AutomationAPI.Repositories
{
    public class TestExecutionNotificationService : ITestExecutionNotificationService
    {
        private readonly IUserRepository _userRepo;
        private readonly IEmailService _emailService;
        private readonly ILogger<TestExecutionNotificationService> _logger;
        private readonly SqlDataAccessHelper _db;
        private readonly IConfiguration _configuration;

        public TestExecutionNotificationService(
            IUserRepository userRepo,
            IEmailService emailService,
            SqlDataAccessHelper db,
            ILogger<TestExecutionNotificationService> logger,
            IConfiguration configuration)
        {
            _userRepo = userRepo;
            _emailService = emailService;
            _db = db;
            _logger = logger;
            _configuration = configuration;
        }

        private async Task<int> AddNotificationAsync(int assignmentTestCaseId, string notificationType, int? recipientUserId, string recipientEmail, string message)
        {
            var parameters = new[]
            {
                new SqlParameter("@AssignmentTestCaseId", assignmentTestCaseId),
                new SqlParameter("@NotificationType", notificationType),
                new SqlParameter("@RecipientUserId", (object?)recipientUserId ?? DBNull.Value),
                new SqlParameter("@RecipientEmail", (object?)recipientEmail ?? DBNull.Value),
                new SqlParameter("@Message", (object?)message ?? DBNull.Value)
            };
            return await _db.ExecuteScalarAsync<int>(SqlDbConstants.TestExecutionNotificationAdd, parameters);
        }

        private async Task MarkNotificationAsync(int testExecutionNotificationId, string status)
        {
            var parameters = new[]
            {
                new SqlParameter("@TestExecutionNotificationId", testExecutionNotificationId),
                new SqlParameter("@Status", status)
            };
            await _db.ExecuteNonQueryAsync(SqlDbConstants.TestExecutionNotificationMarkSent, parameters);
        }
    }
}

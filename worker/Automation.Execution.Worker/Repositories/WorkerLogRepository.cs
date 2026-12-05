using Automation.Execution.Worker.Helpers;
using Automation.Execution.Worker.Interfaces;
using Microsoft.Data.SqlClient;

namespace Automation.Execution.Worker.Repositories
{
    public class WorkerLogRepository
        : IWorkerLogRepository
    {
        private readonly SqlDataAccessHelper _db;

        public WorkerLogRepository(
            SqlDataAccessHelper db)
        {
            _db = db;
        }

        public async Task LogAsync(
            string workerName,
            string logLevel,
            string message,
            string? exception = null,
            Guid? correlationId = null)
        {
            var parameters = new[]
            {
                new SqlParameter(
                    "@WorkerName",
                    workerName),

                new SqlParameter(
                    "@LogLevel",
                    logLevel),

                new SqlParameter(
                    "@Message",
                    message),

                new SqlParameter(
                    "@Exception",
                    (object?)exception ?? DBNull.Value),

                new SqlParameter(
                    "@CorrelationId",
                    (object?)correlationId ?? DBNull.Value)
            };

            await _db.ExecuteNonQueryAsync(
                "aut.usp_WorkerServiceLog_Insert",
                parameters);
        }
    }
}

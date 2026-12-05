using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Helpers;
using Shared.Options;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class ProviderRegistrationRepository : IProviderRegistration
    {
        private readonly IDbExecutor _db;
        private readonly IMemoryCache _cache;
        private readonly AppConfigOptions _options;
        private static string GetCacheKey(Guid jobId) => $"job-cron:{jobId:N}";

        public ProviderRegistrationRepository(
            IDbExecutor db, 
            IMemoryCache cache,
            IOptions<AppConfigOptions> options)
        {
            _db = db;
            _cache = cache;
            _options = options.Value;
        }

        public Task<IReadOnlyList<JobCronExp>> RetrieveJobCron(Guid jobId, CancellationToken ct)
            => _cache.GetOrCreateAsync(
                GetCacheKey(jobId),
                async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = _options.CronCacheDuration;
                    entry.Priority = CacheItemPriority.Normal;

                    var rows = await _db.QueryProcAsync<JobCronExp>(
                        procName: CON.DbConstants.StoredProcs.SelectJobCronExp,
                        param: new { JobId = jobId },
                        ct);

                    // Optional: normalize to empty list so you cache "no data" too
                    return (IReadOnlyList<JobCronExp>)(rows?.Count > 0 ? rows : Array.Empty<JobCronExp>());
                });

        public async Task InsertJobRunHistory(Guid jobID, string status, DateTime? startTime, DateTime? endTime,
            string? errMsg, Guid? startedBy, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertJobRunHistory,
                param: new { 
                    JobId = jobID, 
                    Status = status, 
                    StartTime = startTime, 
                    EndTime = endTime, 
                    ErrorMessage = errMsg, 
                    StartedBy = startedBy,
                    UpdatedBy = updatedBy,
                    UpdatedOn = updatedOn
                },
                ct: ct);
        }

        public async Task UpdateJobRunHistory(Guid jobID, string status, DateTime? startTime, DateTime? endTime, 
            string? errMsg, Guid? startedBy, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateJobRunHistory,
                param: new { 
                    JobId = jobID, 
                    Status = status, 
                    StartTime = startTime, 
                    EndTime = endTime, 
                    ErrorMessage = errMsg, 
                    StartedBy = startedBy,
                    UpdatedBy = updatedBy,
                    UpdatedOn = updatedOn
                }, 
                ct: ct);
        }

        public async Task CloseOpenJobsAsync(Guid jobID, string jobName, string status, DateTime? endTime,
            Guid? startedBy, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.CloseAllJobRunHistory,
                param: new { 
                    JobId = jobID, 
                    JobName = jobName, 
                    Status = status, 
                    EndTime = endTime, 
                    StartedBy = startedBy,
                    UpdatedBy = updatedBy,
                    UpdatedOn = updatedOn
                },
                ct: ct);
        }

        public async Task StartAgentJobAsync(string jobName, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(jobName))
                throw new ArgumentException("Job name is required.", nameof(jobName));

            // msdb.dbo.sp_start_job @job_name = N'...'
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.MsdbStartJob,
                param: new { job_name = jobName }, // SQL param must be @job_name
                ct: ct);
        }

        public async Task<EndDateJobResult> ProcessEndDateJob(
            string sourceDBName,
            Guid? updatedBy,
            DateTime? updatedOn,
            CancellationToken ct)
        {
            var (id1s, id2s) =
                await _db.QueryMultipleProcAsync<string, int>(
                    procName: CON.DbConstants.StoredProcs.StartEndDateJob,
                    param: new
                    {
                        SourceDBName = sourceDBName,
                        UpdatedBy = updatedBy,
                        UpdatedOn = updatedOn
                    },
                    ct: ct);

            return new EndDateJobResult
            {
                RegistrationId = id1s,
                ProviderRegistrationLoadId = id2s
            };
        }

        public async Task RunCustomScript(Guid? updatedBy, DateTime? updatedOn, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.RunCustomScriptPR,
                param: new
                {
                    UpdatedBy = updatedBy,
                    UpdatedOn = updatedOn
                },
                ct: ct);
        }

        public async Task PromoteProviderRegistrationLoadToPerm(Guid? updatedBy, DateTime? updatedOn, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.PromoteProviderRegistrationLoadToPerm,
                param: new
                {
                    UpdatedBy = updatedBy,
                    UpdatedOn = updatedOn
                },
                ct: ct);
        }

        public async Task StartEndDateJob(string sourceDBName, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.StartEndDateJob, 
                param: new
                {
                    SourceDBName = sourceDBName,
                    UpdatedBy = updatedBy,
                    UpdatedOn = updatedOn
                },
                ct: ct);
        }

        public async Task<(int Status, DateTime? EndUtc)> WaitForAgentJobCompletionAsync(
            string jobName,
            TimeSpan pollInterval,
            TimeSpan timeout,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(jobName))
                throw new ArgumentException("Job name is required.", nameof(jobName));
            if (pollInterval <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(pollInterval), "Poll interval must be > 0.");
            if (timeout <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(timeout), "Timeout must be > 0.");

            var deadline = DateTimeOffset.UtcNow + timeout;

            while (DateTimeOffset.UtcNow < deadline)
            {
                ct.ThrowIfCancellationRequested();

                // Query latest activity for the job
                var rows = await _db.QueryTextAsync(
                    sql: CON.DbConstants.SqlText.MsdbAgentJobStatusQuery,
                    param: new { job_name = jobName },
                    map: r => new
                    {
                        Start = r.GetDateTimeNullable("start_execution_date"),
                        Stop = r.GetDateTimeNullable("stop_execution_date"),
                        Outcome = r.GetInt32Nullable("last_run_outcome")
                    },
                    ct: ct);

                if (rows.Count > 0)
                {
                    var row = rows[0];

                    // If there is a stop time AND an outcome, job has completed; return both
                    if (row.Stop.HasValue && row.Outcome.HasValue)
                    {
                        // Return the raw status code (0=Failed,1=Succeeded,2=Retry,3=Canceled,5=Unknown) and end time
                        return (row.Outcome.Value, row.Stop.Value);
                    }

                    // If it's currently running (start set, stop null), keep polling
                    if (row.Start.HasValue && !row.Stop.HasValue)
                    {
                        await Task.Delay(pollInterval, ct);
                        continue;
                    }

                    // If not running and no outcome available, treat as unknown/idle
                    if (!row.Outcome.HasValue)
                    {
                        return (CON.DbConstants.SsisJobStatuses.Unknown, row.Stop);
                    }
                }

                // No rows yet or not completed; wait and retry
                await Task.Delay(pollInterval, ct);
            }

            // Timed out: best-effort snapshot before returning
            var snapshot = await _db.QueryTextAsync(
                sql: CON.DbConstants.SqlText.MsdbAgentJobStatusQuery,
                param: new { job_name = jobName },
                map: r => new
                {
                    Stop = r.GetDateTimeNullable("stop_execution_date"),
                    Outcome = r.GetInt32Nullable("last_run_outcome")
                },
                ct: ct);

            var endUtc = snapshot.Count > 0 ? snapshot[0].Stop : null;
            var status = snapshot.Count > 0 && snapshot[0].Outcome.HasValue
                ? snapshot[0].Outcome.Value
                : CON.DbConstants.SsisJobStatuses.Unknown;

            return (status, endUtc);
        }

    }
}
using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IProviderRegistration
    {
        Task<IReadOnlyList<JobCronExp>> RetrieveJobCron(Guid JobId, CancellationToken ct);

        Task StartAgentJobAsync(string jobName, CancellationToken ct);

        Task<(int Status, DateTime? EndUtc)> WaitForAgentJobCompletionAsync(
            string jobName,
            TimeSpan pollInterval,
            TimeSpan timeout,
            CancellationToken ct);

        Task InsertJobRunHistory(Guid jobID, string status, DateTime? startTime, DateTime? endTime,
            string? errMsg, Guid? startedBy, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct);

        Task UpdateJobRunHistory(Guid jobID, string status, DateTime? startTime, DateTime? endTime,
            string? errMsg, Guid? startedBy, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct);

        Task CloseOpenJobsAsync(Guid jobID, string jobName, string status, DateTime? endTime,
            Guid? startedBy, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct);

        Task StartEndDateJob(string sourceDBName, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct);

        Task RunCustomScript(Guid? updatedBy, DateTime? updatedOn, CancellationToken ct);

        Task PromoteProviderRegistrationLoadToPerm(Guid? updatedBy, DateTime? updatedOn, CancellationToken ct);

        Task<EndDateJobResult> ProcessEndDateJob(string sourceDBName, Guid? updatedBy, DateTime? updatedOn, CancellationToken ct);
    }
}

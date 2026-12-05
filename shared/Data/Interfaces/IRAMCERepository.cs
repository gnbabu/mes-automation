using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IRAMCERepository
    {
        Task InsertRAMCE_MESSAGE(RAMCEMessageEntry mqEntry, CancellationToken ct);

        Task UpdateRAMCE_MESSAGE(RAMCEMessageEntry mqEntry, CancellationToken ct);
        Task UpdateRAMCE_MESSAGEStatus(RAMCEMessageEntry mqEntry, CancellationToken ct);
        Task UpdateRAMCE_MESSAGEStatusBulk(IEnumerable<Guid> messageId, CancellationToken ct);
        Task<int> GetRegIDFromMedAndOrNPI(RAMCEMessageEntry mqEntry, CancellationToken ct);
        Task UpdateRACByMsgId(RAMCEMessageEntry mqEntry, CancellationToken ct);
        Task UpdateRACOnBaseIdByMsgId(RAMCEMessageEntry mqEntry, CancellationToken ct);
        Task InsertRAMCE_Failed_File_Retry_Entry(RAMCE_Failed_File_Retry_Entry request, CancellationToken ct);
        Task<bool> GetCanRetryFailedFile(RAMCEFileDetail fileDetail, CancellationToken ct);
        Task<long> InsertRAMCEZipBatch(RAMCEZipBatch zipBatch, CancellationToken ct);
        Task InsertRAMCEZipBatchDetails(IEnumerable<RAMCEZipBatchDetail> details, CancellationToken ct);
        Task<JobDetail?> GetJob(string jobName);
        Task<bool> UpdateJobLastRan(string id);
        Task<RAMCEZipBatch?> GetZipBatchByName(string zipFileName);
        Task UpdateRAMCEZipBatchS3Key(long zipBatchId, string s3Key, CancellationToken cancellationToken);
        Task<int> GetNextBatchNumber(string planName, DateTime batchDate, CancellationToken cancellationToken = default);
        Task<QueueAcquireResult?> TryAcquireQueueWork(string s3Bucket, string s3Key, string routingKey, string fileName, string sourceSystem, Guid createdBy, CancellationToken ct);
        Task<RAMCES3Source?> GetS3SourceByMessageIdAsync(Guid messageId, CancellationToken ct);
    }
}

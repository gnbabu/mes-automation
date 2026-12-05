using Dapper;
using Microsoft.Data.SqlClient;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using System.Data;
using static Dapper.SqlMapper;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class SqlRAMCERepository : IRAMCERepository
    {
        private readonly IDbExecutor _db;

        public SqlRAMCERepository(IDbExecutor db) => _db = db;

        public async Task InsertRAMCE_MESSAGE(RAMCEMessageEntry mqEntry, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertRAMCE_MESSAGE,
                param: new
                {
                    MESSAGE_ID = mqEntry.msgID,
                    S3_BUCKET = mqEntry.s3Bucket,
                    S3_KEY = mqEntry.s3Key,
                    STATUS = mqEntry.s3Status,
                    RABBIT_MQ = mqEntry.rabbitMQName,
                    SOURCE_SYSTEM = mqEntry.sourceSystem,
                    SOURCE_FILENAME = mqEntry.sourceFileName,
                    CONTENT_SHA256 = mqEntry.contentSHA256,
                    CreatedBy = mqEntry.CreatedBy,
                    CreatedOn = mqEntry.CreatedOn,
                    UpdatedBy = mqEntry.UpdatedBy,
                    UpdatedOn = mqEntry.UpdatedOn
                },
                ct: ct);
        }

        public async Task UpdateRAMCE_MESSAGE(RAMCEMessageEntry mqEntry, CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateRAMCE_MESSAGE,
                param: new
                {
                    MESSAGE_ID = mqEntry.msgID,
                    S3_BUCKET = mqEntry.s3Bucket,
                    S3_KEY = mqEntry.s3Key,
                    STATUS = mqEntry.s3Status,
                    CONTENT_SHA256 = mqEntry.contentSHA256,
                    UpdatedBy = mqEntry.UpdatedBy,
                    UpdatedOn = mqEntry.UpdatedOn
                },
                ct: ct);
        }

        public async Task UpdateRAMCE_MESSAGEStatus(RAMCEMessageEntry mqEntry, CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateRAMCE_MESSAGEStatus,
                param: new
                {
                    MESSAGE_ID = mqEntry.msgID,
                    STATUS = mqEntry.s3Status,
                    UpdatedBy = mqEntry.UpdatedBy,
                    UpdatedOn = mqEntry.UpdatedOn
                },
                ct: ct);
        }

        public async Task UpdateRAMCE_MESSAGEStatusBulk(
    IEnumerable<Guid> messageIds,
    CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs
                        .UpdateRAMCE_MESSAGEStatusBulk,
                param: new
                {
                    MessageIds =
                        BuildMessageIdTvp(messageIds),

                    Status =
                        CON.AppConstants
                            .MQMessageStatuses
                            .Zipped,

                    UpdatedBy =
                        new Guid(
                            CON.AppConstants.ListedJobs
                                .RAMCEZipWorkerService)
                },
                ct: ct);
        }

        private static ICustomQueryParameter BuildMessageIdTvp(
    IEnumerable<Guid> messageIds)
        {
            var table = new DataTable();

            table.Columns.Add(
                "MessageId",
                typeof(Guid));

            foreach (var messageId in messageIds.Distinct())
            {
                table.Rows.Add(messageId);
            }

            return table.AsTableValuedParameter(
                "dbo.GuidList");
        }

        public async Task UpdateRACOnBaseIdByMsgId(RAMCEMessageEntry mqEntry, CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateRACOnBaseIdByMsgId,
                param: new
                {
                    MESSAGE_ID = mqEntry.msgID,
                    STATUS = mqEntry.s3Status,
                    UpdatedBy = mqEntry.UpdatedBy,
                    UpdatedOn = mqEntry.UpdatedOn,
                    DocID = mqEntry.DocID
                },
                ct: ct);
        }


        public async Task UpdateRACByMsgId(RAMCEMessageEntry mqEntry, CancellationToken ct)
        {
            // Build TVP once from the ICN collection
            var icnTvp = BuildIcnTvp(mqEntry.ICNS);

            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateRACByMsgId,
                param: new
                {
                    MESSAGE_ID = mqEntry.msgID,
                    STATUS = mqEntry.s3Status,
                    UpdatedBy = mqEntry.UpdatedBy,
                    UpdatedOn = mqEntry.UpdatedOn,
                    UUID = mqEntry.UUID,
                    NPI = mqEntry.NPI,
                    RANumber = mqEntry.RANumber,
                    RADate = mqEntry.RADate,
                    SenderID = mqEntry.SENDERID,
                    TaxID = mqEntry.TAXID,
                    MedicaidID = mqEntry.MEDICAID_ID,
                    EdiTransactionType = mqEntry.EdiTransactionType,
                    DocumentName = mqEntry.DocumentName,
                    DocumentType = mqEntry.DocumentType,
                    ReceiverID = mqEntry.ReceiverID,
                    ICNs = icnTvp
                },
                ct: ct);
        }


        private static ICustomQueryParameter BuildIcnTvp(IEnumerable<string>? icns)
        {
            var table = new DataTable();
            table.Columns.Add("ICN", typeof(string));

            if (icns != null)
            {
                foreach (var icn in icns)
                {
                    if (string.IsNullOrWhiteSpace(icn)) continue;
                    var v = icn.Trim();
                    if (v.Length > 30) v = v.Substring(0, 30); // optional: enforce UDTT length
                    table.Rows.Add(v);
                }
            }

            // Must match UDTT name in SQL Server
            return table.AsTableValuedParameter("dbo.ICNList");
        }


        public async Task<int> GetRegIDFromMedAndOrNPI(RAMCEMessageEntry mqEntry, CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<int>(
                procName: CON.DbConstants.StoredProcs.GetRegIDFromMedAndOrNPI,
                param: new
                {
                    MEDICAID_ID = mqEntry.MEDICAID_ID,
                    NPI = mqEntry.NPI
                },
                ct: ct);
        }

        public async Task InsertRAMCE_Failed_File_Retry_Entry(RAMCE_Failed_File_Retry_Entry failedEntry, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertRAMCEFailedFileRetryUpsert,
                param: new
                {
                    FileName = failedEntry.FileName,
                    PlanName = failedEntry.PlanName,
                    MessageId = failedEntry.MessageId,
                    ErrorMessage = failedEntry.ErrorMessage,
                    CreatedBy = failedEntry.CreatedBy,
                    UpdatedBy = failedEntry.UpdatedBy
                },
                ct: ct);
        }

        /// <summary>
        /// Determines whether a failed file is eligible for another processing attempt
        /// by checking its existing retry count against the configured maximum retry limit.
        /// </summary>
        /// <param name="fileName">Name of the file to evaluate for reprocessing.</param>
        /// <param name="createdBy">Identifier of the service or process that created the retry records.</param>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>
        /// <c>true</c> if the file can be retried because its retry count is below the allowed limit;
        /// otherwise, <c>false</c>.
        /// </returns>
        public async Task<bool> GetCanRetryFailedFile(RAMCEFileDetail fileDetails, CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<bool>(
                    procName: CON.DbConstants.StoredProcs.GetRAMCECanRetryFailedFile,
                    param: new
                    {
                        FileName = fileDetails.FileName,
                        MessageId = fileDetails.MessageId == Guid.Empty ? (Guid?)null : fileDetails.MessageId,
                        CreatedBy = fileDetails.JobId
                    },
                    ct: ct);
        }

        public async Task<long> InsertRAMCEZipBatch(RAMCEZipBatch zipBatch, CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<long>(
                procName: CON.DbConstants.StoredProcs.InsertRAMCEZipBatch,
                param: new
                {
                    zipBatch.PlanName,
                    zipBatch.ZipFileName,
                    zipBatch.FileCount,
                    zipBatch.BatchNumber,
                    zipBatch.S3Key,
                    zipBatch.CreatedBy,
                    zipBatch.CreatedDateTime
                },
                ct: ct);
        }

        public async Task InsertRAMCEZipBatchDetails(IEnumerable<RAMCEZipBatchDetail> details, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertRAMCEZipBatchDetailBulk,
                param: new
                {
                    Details = BuildZipBatchDetailTvp(details)
                },
                ct: ct);
        }

        private static ICustomQueryParameter BuildZipBatchDetailTvp(
    IEnumerable<RAMCEZipBatchDetail>? details)
        {
            var table = new DataTable();

            table.Columns.Add("ZipBatchId", typeof(long));
            table.Columns.Add("FileName", typeof(string));
            table.Columns.Add("MessageId", typeof(Guid));
            table.Columns.Add("CreatedBy", typeof(string));

            if (details != null)
            {
                foreach (var detail in details)
                {
                    table.Rows.Add(
                        detail.ZipBatchId,
                        detail.FileName,
                        detail.MessageId,
                        detail.CreatedBy);
                }
            }

            return table.AsTableValuedParameter(
                "dbo.RAMCEZipBatchDetailType");
        }

        public async Task<JobDetail?> GetJob(string jobId)
        {
            return await _db.QuerySingleOrDefaultProcAsync<JobDetail>(
                procName: CON.DbConstants.StoredProcs.GetJobById,
                param: new
                {
                    Id = Guid.Parse(jobId)
                });
        }

        public async Task<bool> UpdateJobLastRan(string id)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateJobLastRan,
                param: new
                {
                    JobId = Guid.Parse(id)
                });

            return true;
        }

        public async Task<RAMCEZipBatch?> GetZipBatchByName(string zipFileName)
        {
            return await _db.QuerySingleOrDefaultProcAsync<RAMCEZipBatch>(
                procName: CON.DbConstants.StoredProcs.GetRAMCEZipBatchByName,
                param: new
                {
                    ZipFileName = zipFileName
                });
        }

        public async Task UpdateRAMCEZipBatchS3Key(long zipBatchId, string s3Key, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateRAMCEZipBatchS3Key,
                param: new
                {
                    ZipBatchId = zipBatchId,
                    S3Key = s3Key
                },
                ct: ct);
        }

        public async Task<int> GetNextBatchNumber(string planName, DateTime batchDate, CancellationToken cancellationToken)
        {
            return await _db.QuerySingleOrDefaultProcAsync<int>(
                procName: CON.DbConstants.StoredProcs.GetRAMCEGetNextBatchNumber,
                new
                {
                    PlanName = planName,
                    BatchDate = batchDate.Date
                },
                ct: cancellationToken);
        }

        public async Task<QueueAcquireResult?> TryAcquireQueueWork(string s3Bucket, string s3Key, string routingKey, string fileName, string sourceSystem, Guid createdBy, CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<QueueAcquireResult>(
                procName: CON.DbConstants.StoredProcs.RAMCETryAcquireQueueWork,
                param: new
                {
                    S3Bucket = s3Bucket,
                    S3Key = s3Key,
                    RabbitMQ = routingKey,
                    SourceSystem = sourceSystem,
                    SourceFileName = fileName,
                    CreatedBy = createdBy
                },
                ct: ct);
        }

        public async Task<RAMCES3Source?> GetS3SourceByMessageIdAsync(Guid messageId, CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<RAMCES3Source>(
                procName: CON.DbConstants.StoredProcs.RAMCEGetS3SourceByMessageId,
                param: new
                {
                    MessageId = messageId
                },
                ct: ct);
        }
    }
}

using Amazon.Runtime.Internal.Util;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using static Shared.Data.Constants.AppConstants;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class SqlSIMQRepository : ISIMQRepository
    {
        private readonly IDbExecutor _db;

        public SqlSIMQRepository(IDbExecutor db) => _db = db;


        public Task<IReadOnlyList<ProviderStagingRow>> FetchPendingAsync(int batchSize, CancellationToken ct)
                => _db.QueryProcAsync<ProviderStagingRow>(
                    procName: CON.DbConstants.StoredProcs.Insert,
                    param: new { batch_size = batchSize }, // match proc parameter names
                    ct);

        public Task MarkProcessedAsync(long id, CancellationToken ct)
            => _db.ExecuteProcAsync(
                procName: "dbo.sp_acct_provider_mark_processed",
                param: new { id },
                ct);

        public Task MarkErrorAsync(long id, string error, CancellationToken ct)
            => _db.ExecuteProcAsync(
                procName: "dbo.sp_acct_provider_mark_error",
                param: new { id, error_message = error },
                ct);

        public async Task InsertMQ_MESSAGE(MQMessageEntry mqEntry, CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertMQ_MESSAGE,
                param: new
                {
                    MESSAGE_ID = mqEntry.msgID,
                    S3_BUCKET = mqEntry.s3Bucket,
                    S3_KEY = mqEntry.s3Key,
                    S3_VERSION_ID = mqEntry.s3VersionId,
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

        public async Task UpdateMQ_MESSAGE(MQMessageEntry mqEntry, CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateMQ_MESSAGE,
                param: new
                {
                    MESSAGE_ID = mqEntry.msgID,
                    S3_BUCKET = mqEntry.s3Bucket,
                    S3_KEY = mqEntry.s3Key,
                    S3_VERSION_ID = mqEntry.s3VersionId,
                    STATUS = mqEntry.s3Status,
                    CONTENT_SHA256 = mqEntry.contentSHA256,
                    UpdatedBy = mqEntry.UpdatedBy,
                    UpdatedOn = mqEntry.UpdatedOn,
                    SI_Transaction_Key = mqEntry.si_transaction_key
                },
                ct: ct);
        }

        public async Task UpdateTransactionQueueEVVProvAck(
            EVVProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateTRANSACTION_QUEUEBySIKey,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    EVV_RESPONSE_CODE = entry.ResponseCode,
                    EVV_RESPONSE_TYPE = entry.ResponseType,
                    EVV_RESPONSE_MESSAGE = entry.ResponseMsg,
                    EVV_TIMESTAMP = entry.TimeStamp,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateTransactionQueueFIProvAckEntry(
            FIProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateTRANSACTION_QUEUEBySIKey,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    ACK_RESPONSE_CODE = entry.ResponseCode,
                    ACK_RESPONSE_TYPE = entry.ResponseType,
                    ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    ACK_RESPONSE_DETAILS = string.Empty,
                    ACK_TIMESTAMP = entry.TimeStamp,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy
                },
                ct: ct);
        }
        public async Task InsertUpdateEFTTransactionQueueFIProvAckEntry(
    FIProvAckEntry entry,string medicaid_id,
    Guid updatedBy,
    CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertUpdateEFTTransactionQueue,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    FI_ACK_RESPONSE_CODE = entry.ResponseCode,
                    FI_ACK_RESPONSE_TYPE = entry.ResponseType,
                    FI_ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    FI_ACK_RESPONSE_DETAILS = string.Empty,
                    FI_ACK_TIMESTAMP = entry.TimeStamp,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy,
                    Medicaid_ID = medicaid_id
                },
                ct: ct);
        }
        public async Task UpdateTransactionQueueMITSProvAckEntry(
            MITSProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateTRANSACTION_QUEUEBySIKey,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    MITS_RESPONSE_CODE = entry.ResponseCode,
                    MITS_RESPONSE_TYPE = entry.ResponseType,
                    MITS_RESPONSE_MESSAGE = entry.ResponseMsg,
                    MITS_RESPONSE_DETAILS = string.Empty,
                    MITS_TIMESTAMP = entry.TimeStamp,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateTransactionQueuePCWProvAckEntry(
            PCWProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateTRANSACTION_QUEUEBySIKey,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    ACK_RESPONSE_CODE = entry.ResponseCode,
                    ACK_RESPONSE_TYPE = entry.ResponseType,
                    ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    ACK_RESPONSE_DETAILS = string.Empty,
                    ACK_TIMESTAMP = entry.TimeStamp,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateTransactionQueuePSMProvAckEntry(
            PSMProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateTRANSACTION_QUEUEBySIKey,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    ACK_RESPONSE_CODE = entry.ResponseCode,
                    ACK_RESPONSE_TYPE = entry.ResponseType,
                    ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    ACK_RESPONSE_DETAILS = string.Empty,
                    ACK_TIMESTAMP = entry.TimeStamp,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateTransactionQueueSIProvEntry(
            SIProvEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateTRANSACTION_QUEUEBySIKey,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    SI_ACK_RESPONSE_CODE = entry.ResponseCode,
                    SI_ACK_RESPONSE_TYPE = entry.ResponseType,
                    SI_ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateProvRegSIOutboundEntry(
            SIProvRegEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcPRAsync( 
                connName: CON.DbConstants.Connections.provregistration,
                procName: CON.DbConstants.StoredProcs.UpdateOUTBOUNDREQRESSIACK,
                param: new
                {
                    SITTransactionKey = entry.siKey,
                    SI_ACK_RESPONSE_CODE = entry.ResponseCode,
                    SI_ACK_RESPONSE_TYPE = entry.ResponseType,
                    SI_ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    SI_ACK_RESPONSE_DETAILS = string.Empty,
                    SI_ACK_TIMESTAMP = entry.TimeStamp,
                    UpdatedOn = DateTime.Now,
                    UpdatedBy = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateProvRegFIOutboundEntry(
            FIProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcPRAsync(
                connName: CON.DbConstants.Connections.provregistration,
                procName: CON.DbConstants.StoredProcs.UpdateOUTBOUNDREQRESFIACK,
                param: new
                {
                    SITTransactionKey = entry.siKey,
                    FI_ACK_RESPONSE_CODE = entry.ResponseCode,
                    FI_ACK_RESPONSE_TYPE = entry.ResponseType,
                    FI_ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    FI_ACK_RESPONSE_DETAILS = string.Empty,
                    FI_ACK_TIMESTAMP = entry.TimeStamp,
                    UpdatedOn = DateTime.Now,
                    UpdatedBy = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateProvRegSPBMOutboundEntry(
            SPBMProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcPRAsync(
                connName: CON.DbConstants.Connections.provregistration,
                procName: CON.DbConstants.StoredProcs.UpdateOUTBOUNDREQRESSPBMACK,
                param: new
                {
                    SITTransactionKey = entry.siKey,
                    SPBM_ACK_RESPONSE_CODE = entry.ResponseCode,
                    SPBM_ACK_RESPONSE_TYPE = entry.ResponseType,
                    SPBM_ACK_RESPONSE_MESSAGE = entry.ResponseMsg,
                    SPBM_ACK_RESPONSE_DETAILS = string.Empty,
                    SPBM_ACK_TIMESTAMP = entry.TimeStamp,
                    UpdatedOn = DateTime.Now,
                    UpdatedBy = updatedBy
                },
                ct: ct);
        }

        public async Task UpdateTransactionQueueSPBMProvAckEntryk(
            SPBMProvAckEntry entry,
            Guid updatedBy,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.UpdateTRANSACTION_QUEUEBySIKey,
                param: new
                {
                    SI_TRANSACTION_KEY = entry.siKey,
                    SPBM_RESPONSE_CODE = entry.ResponseCode,
                    SPBM_RESPONSE_TYPE = entry.ResponseType,
                    SPBM_RESPONSE_MESSAGE = entry.ResponseMsg,
                    SPBM_RESPONSE_DETAILS = string.Empty,
                    SPBM_TIMESTAMP = entry.TimeStamp,
                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = updatedBy
                },
                ct: ct);
        }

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

        public async Task<int> GetRegIdByMedicaidIdAsync(
            string medID,
            CancellationToken ct)
        {
            var rows = await _db.QueryProcAsync<NotificationModels.GetRegIDs>(
                procName: CON.DbConstants.StoredProcs.UpdateSelectREGIDByMedicaidID,
                param: new { medicaid_id = medID },
                ct);

            // Expecting at most one reg_id for a Medicaid ID
            return rows != null && rows.Count > 0
                ? rows[0].regID
                : 0;
        }

        public async Task<string> GetRecipientsAsync(
            int sendToTypeID,
            int regId,
            CancellationToken ct)
        {
            try
            {
                var rows = await _db.QueryProcAsync<NotificationModels.EmailRecipient>(
                    procName: CON.DbConstants.StoredProcs.SelectEmailRecipients,
                    param: new
                    {
                        SendToTypeID = sendToTypeID,
                        RegID = regId
                    },
                    ct);

                if (rows == null || rows.Count == 0)
                {
                    return string.Empty;
                }

                // Match legacy behavior: comma-separated emails
                return string.Join(
                    ",",
                    rows
                        .Where(r => !string.IsNullOrWhiteSpace(r.EmailAddress))
                        .Select(r => r.EmailAddress));
            }
            catch (Exception ex)
            {
                return string.Empty;
            }
        }

        public async Task<ProviderContactInfo?> GetProviderContactInfoAsync(
            string regId,
            CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<ProviderContactInfo>(
                procName: CON.DbConstants.StoredProcs.SelectRegProvider,
                param: new { REG_ID = regId },
                ct);
        }

        public async Task CreateCommunicationEventAsync(
            string regId, string templateName, IReadOnlyDictionary<string, object> fields, CancellationToken ct)
        {
            // 1️⃣ Communication Event Type = Email (legacy behavior)
            var comTypeId = await _db.QuerySingleOrDefaultProcAsync<int>(
                procName: CON.DbConstants.StoredProcs.SelectCommunicationEventTypes,
                param: new { CommunicationEventType = "Email" },
                CancellationToken.None);

            // 2️⃣ Extract values from fields (legacy-style implicit state)
            var emailTo = fields.TryGetValue("RECIPIENTS", out var toObj)
                ? toObj?.ToString()
                : string.Empty; 
            
            var emailFrom = fields.TryGetValue("FROMADDRESS", out var fromObj)
                ? fromObj?.ToString()
                : string.Empty;

            var subject = fields.TryGetValue("SUBJECT", out var subObj)
                ? subObj?.ToString()
                : string.Empty;

            var body = fields.TryGetValue("BODY", out var bodyObj)
                ? bodyObj?.ToString()
                : string.Empty;

            var genericBody = fields.TryGetValue("GENERIC_BODY", out var genObj)
                ? genObj?.ToString()
                : body;

            var isEmailSent = fields.TryGetValue("isEmailSent", out var sentObj)
                && sentObj is bool sent
                    ? sent
                    : false;

            var logMessage = fields.TryGetValue("log_message", out var logObj)
                ? logObj?.ToString()
                : null;

            // 3️⃣ Insert Communication Event + Email audit (1‑to‑1 with legacy)
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertCommunicationEvent,
                param: new
                {
                    COMMUNICATION_EVENT_TYPE_ID = comTypeId,
                    COMMUNICATION_EVENT_VALUE = string.Empty,
                    COMMUNICATION_EVENT_DATE_TIME = DateTime.Now,

                    EMAIL_FROM = emailFrom,
                    EMAIL_TO = emailTo,
                    SUBJECT = subject,
                    BODY = body,
                    GENERIC_BODY = genericBody,

                    TEMPLATE_NAME = templateName,
                    KEY_VALUE_PAIR = string.Join(
                        ",",
                        fields.Select(kvp => $"{kvp.Key}:{kvp.Value}")
                    ),

                    REG_ID = regId,
                    USER_ID = new Guid(CON.AppConstants.ListedJobs.ProcessorWorkerService),

                    LAST_MODIFIED_DATE_TIME = DateTime.Now,
                    LAST_MODIFIED_USER = new Guid(CON.AppConstants.ListedJobs.ProcessorWorkerService),

                    isEmailSent = isEmailSent,
                    log_message = logMessage
                },
                CancellationToken.None);
        }

        public async Task InsertSmsAuditAsync(
            string regId,
            string phone,
            string body,
            string subject,
            string result,
            CancellationToken ct)
        {
            await _db.ExecProcAsync(
                procName: CON.DbConstants.StoredProcs.InsertSms,
                param: new
                {
                    REG_ID = regId,
                    BODY = body,
                    SUBJECT = subject,
                    PHONE = phone,
                    RESULT = result,
                    UpdateUser = Guid.Parse(CON.AppConstants.ListedJobs.ProcessorWorkerService)
                }, ct);
        }

        public async Task<IReadOnlyList<ProviderPhone>> GetProviderPhonesAsync(
            string regId,
            CancellationToken ct)
        {
            // Legacy: ADDRESS_TYPE_ID = 8 (Provider Contact)
            var rows = await _db.QueryProcAsync<ProviderPhoneRow>(
                procName: CON.DbConstants.StoredProcs.SelectProviderAddressInfo, // usp_SelectProviderAddressInfo
                param: new
                {
                    REG_ID = regId,
                    ADDRESS_TYPE_ID = 8
                },
                ct);

            if (rows is null || rows.Count == 0)
                return Array.Empty<ProviderPhone>();

            var phones = new List<ProviderPhone>();

            foreach (var row in rows)
            {
                // Legacy priority: PHONE1 / CAN_TEXT1
                if (row.CAN_TEXT1 && !string.IsNullOrWhiteSpace(row.PHONE1))
                {
                    phones.Add(new ProviderPhone
                    {
                        Number = row.PHONE1,
                        CanText = true
                    });
                }

                // Legacy fallback: PHONE2 / CAN_TEXT2
                if (row.CAN_TEXT2 && !string.IsNullOrWhiteSpace(row.PHONE2))
                {
                    phones.Add(new ProviderPhone
                    {
                        Number = row.PHONE2,
                        CanText = true
                    });
                }
            }

            return phones;
        }
    }
}

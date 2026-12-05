using Shared.Data.Interfaces;
using Shared.Data.Models;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class SqlEmailNotificationRepository
        : IEmailNotificationRepository
    {
        private readonly IDbExecutor _db;

        public SqlEmailNotificationRepository(
            IDbExecutor db) => _db = db;

        public async Task<IEnumerable<EmailNotificationQueueModel>>
            GetPendingAsync(CancellationToken ct)
        {
            return await _db.QueryProcAsync<EmailNotificationQueueModel>(
                procName:
                    CON.DbConstants.StoredProcs.EmailNotificationGetPending,
                param: null,
                ct: ct);
        }

        public async Task MarkProcessingAsync(
            int emailNotificationQueueId,
            CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs.EmailNotificationMarkProcessing,
                param: new
                {
                    EmailNotificationQueueId =
                        emailNotificationQueueId
                },
                ct: ct);
        }

        public async Task MarkProcessedAsync(
            int emailNotificationQueueId,
            CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs.EmailNotificationMarkProcessed,
                param: new
                {
                    EmailNotificationQueueId =
                        emailNotificationQueueId
                },
                ct: ct);
        }

        public async Task MarkRetryAsync(
            int emailNotificationQueueId,
            DateTime nextRetryDateTime,
            string errorMessage,
            CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs.EmailNotificationMarkRetry,
                param: new
                {
                    EmailNotificationQueueId =
                        emailNotificationQueueId,
                    NextRetryDateTime =
                        nextRetryDateTime,
                    ErrorMessage =
                        errorMessage
                },
                ct: ct);
        }

        public async Task MarkFailedAsync(
            int emailNotificationQueueId,
            string errorMessage,
            CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs.EmailNotificationMarkFailed,
                param: new
                {
                    EmailNotificationQueueId =
                        emailNotificationQueueId,
                    ErrorMessage =
                        errorMessage
                },
                ct: ct);
        }

        public async Task InsertHistoryAsync(
            EmailNotificationQueueModel notification,
            CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs.EmailNotificationInsertHistory,
                param: new
                {
                    notification.NotificationTypeId,
                    notification.NotificationSourceTypeId,
                    notification.SourceId,
                    notification.RecipientEmails,
                    notification.Subject,
                    notification.PayloadJson
                },
                ct: ct);
        }

        public async Task<int> CreateAsync(
            EmailNotificationQueueModel notification,
            CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<int>(
                procName:
                    CON.DbConstants.StoredProcs.EmailNotificationCreate,
                param: new
                {
                    notification.NotificationTypeCode,
                    notification.NotificationSourceTypeCode,
                    notification.SourceId,
                    notification.RecipientEmails,
                    notification.PayloadJson
                },
                ct: ct);
        }

        public async Task<IEnumerable<string>> GetRecipientEmailsAsync(
            string notificationSourceTypeCode,
            int sourceId,
            string genericAutomationEmail,
            CancellationToken ct)
        {
            return await _db.QueryProcAsync<string>(
                procName:
                    CON.DbConstants.StoredProcs
                        .EmailNotificationGetRecipientEmails,
                param: new
                {
                    NotificationSourceTypeCode =
                        notificationSourceTypeCode,

                    SourceId =
                        sourceId,

                    GenericAutomationEmail =
                        genericAutomationEmail
                },
                ct: ct);
        }

    }
}
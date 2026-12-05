using Shared.Data.Models;

namespace Shared.Data.Interfaces
{
    public interface IEmailNotificationRepository
    {
        Task<IEnumerable<EmailNotificationQueueModel>>
            GetPendingAsync(CancellationToken ct);

        Task MarkProcessingAsync(
            int emailNotificationQueueId,
            CancellationToken ct);

        Task MarkProcessedAsync(
            int emailNotificationQueueId,
            CancellationToken ct);

        Task MarkRetryAsync(
            int emailNotificationQueueId,
            DateTime nextRetryDateTime,
            string errorMessage,
            CancellationToken ct);

        Task MarkFailedAsync(
            int emailNotificationQueueId,
            string errorMessage,
            CancellationToken ct);

        Task InsertHistoryAsync(
            EmailNotificationQueueModel notification,
            CancellationToken ct);

        Task<int> CreateAsync(
            EmailNotificationQueueModel notification,
            CancellationToken ct);

        Task<IEnumerable<string>> GetRecipientEmailsAsync(
            string notificationSourceTypeCode,
            int sourceId,
            string genericAutomationEmail,
            CancellationToken ct);
    }
}
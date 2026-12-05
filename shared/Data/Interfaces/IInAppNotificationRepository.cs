using Shared.Data.Models;

namespace Shared.Data.Interfaces
{
    public interface IInAppNotificationRepository
    {
        Task<int> CreateAsync(
            InAppNotificationModel notification,
            CancellationToken ct);

        Task<IEnumerable<Guid>> GetRecipientUserIdsAsync(
            string notificationSourceTypeCode,
            int sourceId,
            CancellationToken ct);

        Task<IEnumerable<InAppNotificationModel>> GetUnreadAsync(
            Guid userId,
            CancellationToken ct);

        Task<int> GetUnreadCountAsync(
            Guid userId,
            CancellationToken ct);

        Task<IEnumerable<InAppNotificationModel>> GetByUserAsync(
            Guid userId,
            bool unreadOnly,
            CancellationToken ct);

        Task MarkAsReadAsync(
            int inAppNotificationId,
            Guid userId,
            CancellationToken ct);

        Task MarkAllAsReadAsync(
            Guid userId,
            CancellationToken ct);
    }
}
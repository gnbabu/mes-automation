using Shared.Data.Interfaces;
using Shared.Data.Models;
using CON = Shared.Data.Constants;

namespace Shared.Data.Repositories
{
    public sealed class SqlInAppNotificationRepository
        : IInAppNotificationRepository
    {
        private readonly IDbExecutor _db;

        public SqlInAppNotificationRepository(
            IDbExecutor db) => _db = db;

        public async Task<int> CreateAsync(
            InAppNotificationModel notification,
            CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<int>(
                procName:
                    CON.DbConstants.StoredProcs
                        .InAppNotificationCreate,
                param: new
                {
                    NotificationTypeCode =
                        notification.NotificationTypeCode,

                    NotificationSourceTypeCode =
                        notification.NotificationSourceTypeCode,

                    SourceId =
                        notification.SourceId,

                    Title =
                        notification.Title,

                    Message =
                        notification.Message,

                    LinkUrl =
                        notification.LinkUrl,

                    UserId =
                        notification.UserId,

                    CreatedBy =
                        notification.CreatedBy
                },
                ct: ct);
        }

        public async Task<int> GetUnreadCountAsync(
            Guid userId,
            CancellationToken ct)
        {
            return await _db.QuerySingleOrDefaultProcAsync<int>(
                procName:
                    CON.DbConstants.StoredProcs
                        .InAppNotificationGetUnreadCount,
                param: new
                {
                    UserId = userId
                },
                ct: ct);
        }

        public async Task<IEnumerable<InAppNotificationModel>>
            GetUnreadAsync(
                Guid userId,
                CancellationToken ct)
        {
            return await _db.QueryProcAsync<InAppNotificationModel>(
                procName:
                    CON.DbConstants.StoredProcs.InAppNotificationGetUnread,
                param: new
                {
                    UserId = userId
                },
                ct: ct);
        }

        public async Task<IEnumerable<Guid>> GetRecipientUserIdsAsync(
            string notificationSourceTypeCode,
            int sourceId,
            CancellationToken ct)
        {
            return await _db.QueryProcAsync<Guid>(
                procName:
                    CON.DbConstants.StoredProcs
                        .InAppNotificationGetRecipientUserIds,
                param: new
                {
                    NotificationSourceTypeCode =
                        notificationSourceTypeCode,

                    SourceId =
                        sourceId
                },
                ct: ct);
        }

        public async Task MarkAsReadAsync(
            int inAppNotificationId,
            Guid userId,
            CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs.InAppNotificationMarkAsRead,
                param: new
                {
                    InAppNotificationId = inAppNotificationId,
                    UserId = userId
                },
                ct: ct);
        }

        public async Task MarkAllAsReadAsync(
            Guid userId,
            CancellationToken ct)
        {
            await _db.ExecuteProcAsync(
                procName:
                    CON.DbConstants.StoredProcs.InAppNotificationMarkAllAsRead,
                param: new
                {
                    UserId = userId
                },
                ct: ct);
        }

        public async Task<IEnumerable<InAppNotificationModel>> GetByUserAsync(
            Guid userId,
            bool unreadOnly,
            CancellationToken ct)
        {
            return await _db.QueryProcAsync<InAppNotificationModel>(
                procName:
                    CON.DbConstants.StoredProcs
                        .InAppNotificationGetByUser,
                param: new
                {
                    UserId = userId,
                    UnreadOnly = unreadOnly
                },
                ct: ct);
        }
    }
}

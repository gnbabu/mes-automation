using Shared.Data.Models;

namespace Shared.Data.Interfaces
{
    public interface INotificationService
    {
        Task NotifyAsync(
            NotificationRequest request,
            CancellationToken ct);
    }
}
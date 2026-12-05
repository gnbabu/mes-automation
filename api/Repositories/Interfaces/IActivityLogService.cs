using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IActivityLogService
    {
        Task LogAsync(
            string entityType,
            int? entityId,
            string entityName,
            string action,
            Guid? userId,
            string userName,
            IEnumerable<ActivityFieldChange>? changes = null,
            object? snapshot = null);

        Task CreatedAsync(
            string entityType,
            int? entityId,
            string entityName,
            Guid? userId,
            string userName,
            object? snapshot = null);

        Task UpdatedAsync(
            string entityType,
            int? entityId,
            string entityName,
            Guid? userId,
            string userName,
            IEnumerable<ActivityFieldChange>? changes = null);

        Task DeletedAsync(
            string entityType,
            int? entityId,
            string entityName,
            Guid? userId,
            string userName,
            object? snapshot = null);

        Task<ActivityLogPagedResult> GetPagedAsync(
            ActivityLogFilter filter);

        Task<IEnumerable<string>> GetDistinctEntityTypesAsync();
    }
}
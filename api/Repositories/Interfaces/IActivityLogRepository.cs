using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IActivityLogRepository
    {
        Task<int> InsertAsync(
            string entityType,
            int? entityId,
            string entityName,
            string action,
            Guid? userId,
            string userName,
            string? details,
            Guid? createdBy);

        Task<ActivityLogPagedResult> GetPagedAsync(
            ActivityLogFilter filter);

        Task<IEnumerable<string>> GetDistinctEntityTypesAsync();
    }
}
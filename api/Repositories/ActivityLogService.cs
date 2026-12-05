using System.Text.Json;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories
{
    public class ActivityLogService : IActivityLogService
    {
        private static readonly JsonSerializerOptions CamelCaseOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        private readonly IActivityLogRepository _repo;
        private readonly ILogger<ActivityLogService> _logger;

        public ActivityLogService(
            IActivityLogRepository repo,
            ILogger<ActivityLogService> logger)
        {
            _repo = repo;
            _logger = logger;
        }

        public async Task LogAsync(
            string entityType,
            int? entityId,
            string entityName,
            string action,
            Guid? userId,
            string userName,
            IEnumerable<ActivityFieldChange>? changes = null,
            object? snapshot = null)
        {
            try
            {
                string? details = null;

                if (changes != null)
                {
                    var changeList = changes.ToList();

                    if (changeList.Count > 0)
                    {
                        details = JsonSerializer.Serialize(
                            new { changes = changeList },
                            CamelCaseOptions);
                    }
                }
                else if (snapshot != null)
                {
                    details = JsonSerializer.Serialize(
                        snapshot,
                        CamelCaseOptions);
                }

                var resolvedUserName =
                    string.IsNullOrWhiteSpace(userName)
                        ? "Unknown"
                        : userName;

                await _repo.InsertAsync(
                    entityType,
                    entityId,
                    entityName,
                    action,
                    userId,
                    resolvedUserName,
                    details,
                    userId);
            }
            catch (Exception ex)
            {
                // Activity logging should never cause the actual
                // business operation to fail.
                _logger.LogWarning(
                    ex,
                    "Failed to write activity log entry for {EntityType}/{EntityId} action {Action}",
                    entityType,
                    entityId,
                    action);
            }
        }

        public Task CreatedAsync(
            string entityType,
            int? entityId,
            string entityName,
            Guid? userId,
            string userName,
            object? snapshot = null)
        {
            return LogAsync(
                entityType,
                entityId,
                entityName,
                "Created",
                userId,
                userName,
                snapshot: snapshot);
        }

        public Task UpdatedAsync(
            string entityType,
            int? entityId,
            string entityName,
            Guid? userId,
            string userName,
            IEnumerable<ActivityFieldChange>? changes = null)
        {
            return LogAsync(
                entityType,
                entityId,
                entityName,
                "Updated",
                userId,
                userName,
                changes: changes);
        }

        public Task DeletedAsync(
            string entityType,
            int? entityId,
            string entityName,
            Guid? userId,
            string userName,
            object? snapshot = null)
        {
            return LogAsync(
                entityType,
                entityId,
                entityName,
                "Deleted",
                userId,
                userName,
                snapshot: snapshot);
        }

        public Task<ActivityLogPagedResult> GetPagedAsync(
            ActivityLogFilter filter)
        {
            return _repo.GetPagedAsync(filter);
        }

        public Task<IEnumerable<string>> GetDistinctEntityTypesAsync()
        {
            return _repo.GetDistinctEntityTypesAsync();
        }
    }
}
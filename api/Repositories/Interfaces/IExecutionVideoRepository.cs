using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IExecutionVideoRepository
    {
        Task<int> InsertAsync(ExecutionVideo video);

        Task<ExecutionVideoContentDto?> GetContentAsync(
            int executionVideoId,
            Guid userId,
            bool canViewAll);

        Task<IReadOnlyList<ExecutionVideoListDto>> GetByExecutionIdAsync(
            int executionId,
            Guid userId,
            bool canViewAll);

        Task<int> GetCountByExecutionIdAsync(
            int executionId,
            Guid userId,
            bool canViewAll);
    }
}
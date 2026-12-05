using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IExecutionRepository
    {
        Task<int> CreateAsync(
            CreateExecutionRequest request);
    }
}

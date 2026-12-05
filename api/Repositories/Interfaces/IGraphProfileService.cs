using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IGraphProfileService
    {
        Task<GraphUserProfile?> GetCurrentUserAsync(
            string entraAccessToken,
            CancellationToken cancellationToken);
    }
}

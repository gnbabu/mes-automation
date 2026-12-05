using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories
{
    public interface INavigationService
    {
        Task<IEnumerable<NavigationModel>> GetByUserGuidAsync(
            Guid userGuid);
    }
}

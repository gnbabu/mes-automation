using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface INavigationRepository
    {
        Task<IEnumerable<NavigationModel>> GetByUserGuidAsync(
            Guid userGuid);
    }
}

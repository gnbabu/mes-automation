using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories
{
    public class NavigationService : INavigationService
    {
        private readonly INavigationRepository _navigationRepository;

        public NavigationService(
            INavigationRepository navigationRepository)
        {
            _navigationRepository = navigationRepository;
        }

        public async Task<IEnumerable<NavigationModel>>
            GetByUserGuidAsync(Guid userGuid)
        {
            return await _navigationRepository
                .GetByUserGuidAsync(userGuid);
        }
    }
}

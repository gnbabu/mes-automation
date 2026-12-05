using AutomationAPI.Helpers;
using AutomationAPI.Repositories;
using AutomationAPI.Repositories.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutomationAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NavigationController : ControllerBase
    {
        private readonly INavigationService _navigationService;

        public NavigationController(
            INavigationService navigationService)
        {
            _navigationService = navigationService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var navigations =
                await _navigationService.GetByUserGuidAsync(
                    User.GetUserGuid());

            return Ok(navigations);
        }
    }
}
using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponse> Login(LoginModel model);
        Task<bool> Register(RegistrationModel model);

        Task<AuthResponse> SsoLogin(SsoLoginRequest request);
    }
}

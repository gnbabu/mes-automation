using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<IEnumerable<Users>> GetAllUsersAsync();
        Task<IEnumerable<Users>> GetAllUsersNewAsync();
        Task<Users> GetUserByIdAsync(Guid userId);
        Task<Users?> GetUserByIdNewAsync(Guid userId);
        Task<Guid> CreateUserAsync(Users user);

        Task<bool> UserExistsAsync(string userName, string email);

        Task UpdateUserAsync(Users user);

        Task UpdateOwnProfileAsync(
            Guid userId,
            int? photoDocumentId,
            string firstName,
            string lastName,
            string? phoneNumber,
            int? timeZone);

        Task DeleteUserAsync(Guid userId);

        Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request);

        Task<PasswordChangeUserModel?> GetUserForPasswordChangeAsync(Guid userId);

        Task SetUserActiveStatusAsync(Guid userId, bool active);
        Task<IEnumerable<UserRole>> GetUserRolesAsync();
        Task<IEnumerable<Users>> GetFilteredUsersAsync(UserFilter filters);
        Task<int> RegisterUserAsync(RegistrationModel model);
        Task<IEnumerable<UserStatus>> GetUserStatusesAsync();
        Task<IEnumerable<AppTimeZone>> GetTimeZonesAsync();
        Task<IEnumerable<PriorityStatus>> GetPriorityStatusesAsync();
        Task<User?> GetUserByEmailAsync(string email);
        Task<Users?> GetUserDetailsByEmailAsync(string email);
        Task<bool> ForgotPasswordAsync(string email, string token, DateTime expiry);
        Task<bool> ResetPasswordAsync(string token, string passwordHash);
        Task<Users> GetUserByUsernameAsync(string username);
        Task UpdateLastLoginAsync(Guid? userId);

        Task<PasswordResetUserModel?> GetUserByResetTokenAsync(
            string token);

        Task<Users?> GetUserByEntraIdentityAsync(
            string entraObjectId,
            string entraTenantId);

        Task LinkEntraIdentityAsync(
            Guid userId,
            string entraObjectId,
            string entraTenantId);

        Task<Guid> CreateSsoUserAsync(
            SsoLoginRequest request);

        Task SyncEntraProfileAsync(
            Guid userId,
            string EmployeeId,
            string email,
            string? firstName,
            string? lastName);
    }
}

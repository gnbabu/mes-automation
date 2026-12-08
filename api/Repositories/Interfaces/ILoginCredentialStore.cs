using AutomationAPI.Repositories.Models;

namespace AutomationAPI.Repositories.Interfaces
{
    public interface ILoginCredentialStore
    {
        Task<string> CreateAsync(
            string secretName,
            LoginUserSecret secret,
            CancellationToken ct = default);

        Task<LoginUserSecret?> GetAsync(
            string secretId,
            CancellationToken ct = default);

        Task UpdateAsync(
            string secretId,
            LoginUserSecret secret,
            CancellationToken ct = default);

        Task DeleteAsync(
            string secretId,
            CancellationToken ct = default);
    }
}
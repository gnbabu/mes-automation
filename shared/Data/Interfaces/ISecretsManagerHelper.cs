using System.Threading;
using System.Threading.Tasks;

namespace Shared.Data.Interfaces
{
    public interface ISecretsManagerHelper
    {
        /*
         * Existing shared-dictionary methods.
         */
        Task<string> GetSecretJsonAsync(
            CancellationToken ct = default);

        Task<string?> GetValueAsync(
            string keyOverride,
            CancellationToken ct = default);

        /*
         * Credential-secret methods.
         */
        Task<string?> GetSecretJsonAsync(
            string secretId,
            CancellationToken ct = default);

        Task<T?> GetSecretAsync<T>(
            string secretId,
            CancellationToken ct = default);

        Task<string> CreateSecretAsync<T>(
            string secretName,
            T value,
            CancellationToken ct = default);

        Task UpdateSecretAsync<T>(
            string secretId,
            T value,
            CancellationToken ct = default);

        Task DeleteSecretAsync(
            string secretId,
            bool forceDeleteWithoutRecovery = false,
            CancellationToken ct = default);
    }
}
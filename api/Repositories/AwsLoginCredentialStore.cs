using Amazon;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace AutomationAPI.Repositories.Services
{
    public sealed class AwsLoginCredentialStore :
        ILoginCredentialStore, IDisposable
    {
        private readonly IAmazonSecretsManager _client;

        public AwsLoginCredentialStore(
            IOptions<CredentialStorageOptions> options)
        {
            var settings = options.Value;

            if (string.IsNullOrWhiteSpace(settings.Region))
            {
                throw new InvalidOperationException(
                    "CredentialStorage:Region is required.");
            }

            _client = new AmazonSecretsManagerClient(
                RegionEndpoint.GetBySystemName(settings.Region));
        }

        public async Task<string> CreateAsync(
            string secretName,
            LoginUserSecret secret,
            CancellationToken ct = default)
        {
            var response = await _client.CreateSecretAsync(
                new CreateSecretRequest
                {
                    Name = secretName,
                    SecretString = JsonSerializer.Serialize(secret)
                },
                ct);

            return response.ARN;
        }

        public async Task<LoginUserSecret?> GetAsync(
            string secretId,
            CancellationToken ct = default)
        {
            var response = await _client.GetSecretValueAsync(
                new GetSecretValueRequest
                {
                    SecretId = secretId
                },
                ct);

            if (string.IsNullOrWhiteSpace(response.SecretString))
            {
                return null;
            }

            return JsonSerializer.Deserialize<LoginUserSecret>(
                response.SecretString);
        }

        public async Task UpdateAsync(
            string secretId,
            LoginUserSecret secret,
            CancellationToken ct = default)
        {
            await _client.PutSecretValueAsync(
                new PutSecretValueRequest
                {
                    SecretId = secretId,
                    SecretString = JsonSerializer.Serialize(secret)
                },
                ct);
        }

        public async Task DeleteAsync(
            string secretId,
            CancellationToken ct = default)
        {
            await _client.DeleteSecretAsync(
                new DeleteSecretRequest
                {
                    SecretId = secretId,
                    RecoveryWindowInDays = 7
                },
                ct);
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }
}
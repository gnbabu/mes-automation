using AutomationAPI.Repositories.Interfaces;
using AutomationAPI.Repositories.Models;
using Microsoft.AspNetCore.DataProtection;
using System.Text.Json;

namespace AutomationAPI.Repositories.Services
{
    public sealed class LocalLoginCredentialStore : ILoginCredentialStore
    {
        private readonly IDataProtector _protector;
        private readonly string _storagePath;

        public LocalLoginCredentialStore(
            IDataProtectionProvider dataProtectionProvider,
            IConfiguration configuration)
        {
            _protector = dataProtectionProvider.CreateProtector(
                "AutomationPortal.LoginCredentials.v1");

            _storagePath = configuration[
                "CredentialStorage:LocalPath"]
                ?? Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData),
                    "AutomationPortal",
                    "Credentials");

            Directory.CreateDirectory(_storagePath);
        }

        public async Task<string> CreateAsync(
            string secretName,
            LoginUserSecret secret,
            CancellationToken ct = default)
        {
            var secretId = Guid.NewGuid().ToString("N");

            await WriteSecretAsync(secretId, secret, ct);

            return $"local:{secretId}";
        }

        public async Task<LoginUserSecret?> GetAsync(
            string secretId,
            CancellationToken ct = default)
        {
            var path = GetSecretPath(secretId);

            if (!File.Exists(path))
                return null;

            var encrypted = await File.ReadAllTextAsync(path, ct);

            var json = _protector.Unprotect(encrypted);

            return JsonSerializer.Deserialize<LoginUserSecret>(json);
        }

        public Task UpdateAsync(
            string secretId,
            LoginUserSecret secret,
            CancellationToken ct = default)
        {
            return WriteSecretAsync(
                ExtractId(secretId),
                secret,
                ct);
        }

        public Task DeleteAsync(
            string secretId,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            var path = GetSecretPath(secretId);

            if (File.Exists(path))
                File.Delete(path);

            return Task.CompletedTask;
        }

        private async Task WriteSecretAsync(
            string secretId,
            LoginUserSecret secret,
            CancellationToken ct)
        {
            var path = GetSecretPath(secretId);

            var json = JsonSerializer.Serialize(secret);

            var encrypted = _protector.Protect(json);

            await File.WriteAllTextAsync(
                path,
                encrypted,
                ct);
        }

        private string GetSecretPath(string secretId)
        {
            var id = ExtractId(secretId);

            return Path.Combine(
                _storagePath,
                $"{id}.secret");
        }

        private static string ExtractId(string secretId)
        {
            var value = secretId.StartsWith(
                "local:",
                StringComparison.OrdinalIgnoreCase)
                ? secretId["local:".Length..]
                : secretId;

            if (!Guid.TryParseExact(value, "N", out _))
            {
                throw new ArgumentException(
                    "Invalid local credential secret identifier.");
            }

            return value;
        }
    }
}
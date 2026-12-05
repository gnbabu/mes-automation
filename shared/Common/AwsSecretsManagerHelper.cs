
using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.Extensions.Configuration;
using Shared.Data.Interfaces;

namespace Shared.Common
{
    /// <summary>
    /// AWS Secrets Manager-backed helper that:
    ///  - Reads SecretsManagerRegion, SecretsManagerDictionary, SecretsManagerKey from IConfiguration
    ///  - Fetches the secret (JSON dictionary) from AWS Secrets Manager
    ///  - Extracts the requested key value if provided
    ///  - Caches the JSON payload for a short TTL to reduce calls
    /// </summary>
    public sealed class AwsSecretsManagerHelper : ISecretsManagerHelper
    {
        private readonly IConfiguration _config;
        private readonly IAmazonSecretsManager _client;
        private readonly TimeSpan _ttl;
        private readonly string _dictionaryKey;

        // Cache: SecretId -> (Json, ExpiresAt)
        private static readonly ConcurrentDictionary<string, (string Json, DateTimeOffset Expires)> Cache = new();

        public AwsSecretsManagerHelper(IConfiguration config,
                                       IAmazonSecretsManager client,
                                       TimeSpan? cacheTtl = null,
                                       string dictionaryKey = null)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _ttl = cacheTtl ?? TimeSpan.FromMinutes(10);
            _dictionaryKey = dictionaryKey;
        }

        public async Task<string> GetSecretJsonAsync(CancellationToken ct = default)
        {
            var secretId = string.IsNullOrWhiteSpace(_dictionaryKey)
                ? _config["SecretsManagerDictionary"]
                : _config[_dictionaryKey];

            if (string.IsNullOrWhiteSpace(secretId))
                throw new InvalidOperationException("Configuration 'SecretsManagerDictionary' is required.");

            // Cache hit?
            if (Cache.TryGetValue(secretId, out var entry) && entry.Expires > DateTimeOffset.UtcNow)
                return entry.Json;

            var req = new GetSecretValueRequest
            {
                SecretId = secretId,
                VersionStage = "AWSCURRENT"
            };

            var resp = await _client.GetSecretValueAsync(req, ct);
            var payload = resp.SecretString ??
                          (resp.SecretBinary is not null ? Convert.ToBase64String(resp.SecretBinary.ToArray()) : string.Empty);

            Cache[secretId] = (payload, DateTimeOffset.UtcNow.Add(_ttl));
            return payload;
        }

        public async Task<string?> GetValueAsync(string keyOverride, CancellationToken ct = default)
        {
            var json = await GetSecretJsonAsync(ct);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException("Secret payload is not a JSON object/dictionary.");

            var key = keyOverride;
            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidOperationException("Configuration 'SecretsManagerKey' is required (or provide keyOverride).");

            if (!root.TryGetProperty(key, out var valueElement))
                return null;

            // Return scalar or raw JSON for non-scalar values
            return valueElement.ValueKind switch
            {
                JsonValueKind.String => valueElement.GetString(),
                JsonValueKind.Number => valueElement.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                JsonValueKind.Null => null,
                _ => valueElement.GetRawText() // object/array
            };
        }
    }
}

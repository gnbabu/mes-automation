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
    public sealed class AwsSecretsManagerHelper :
        ISecretsManagerHelper
    {
        private readonly IConfiguration _config;

        private readonly IAmazonSecretsManager _client;

        private readonly TimeSpan _ttl;

        private readonly string? _dictionaryKey;

        private static readonly ConcurrentDictionary<
            string,
            (string Json, DateTimeOffset Expires)> Cache =
                new();

        private static readonly JsonSerializerOptions
            SerializerOptions =
                new(JsonSerializerDefaults.Web)
                {
                    PropertyNameCaseInsensitive = true
                };

        public AwsSecretsManagerHelper(
            IConfiguration config,
            IAmazonSecretsManager client,
            TimeSpan? cacheTtl = null,
            string? dictionaryKey = null)
        {
            _config =
                config ??
                throw new ArgumentNullException(
                    nameof(config));

            _client =
                client ??
                throw new ArgumentNullException(
                    nameof(client));

            _ttl =
                cacheTtl ??
                TimeSpan.FromMinutes(10);

            _dictionaryKey =
                dictionaryKey;
        }

        /*
         * =====================================================
         * EXISTING SHARED-DICTIONARY METHODS
         * =====================================================
         */

        public async Task<string> GetSecretJsonAsync(
            CancellationToken ct = default)
        {
            var secretId =
                string.IsNullOrWhiteSpace(
                    _dictionaryKey)
                    ? _config[
                        "SecretsManagerDictionary"]
                    : _config[
                        _dictionaryKey];

            if (string.IsNullOrWhiteSpace(secretId))
            {
                throw new InvalidOperationException(
                    "Configuration " +
                    "'SecretsManagerDictionary' " +
                    "is required.");
            }

            return
                await GetSecretJsonAsync(
                    secretId,
                    ct)
                ?? string.Empty;
        }

        public async Task<string?> GetValueAsync(
            string keyOverride,
            CancellationToken ct = default)
        {
            var json =
                await GetSecretJsonAsync(ct);

            using var document =
                JsonDocument.Parse(json);

            var root =
                document.RootElement;

            if (
                root.ValueKind !=
                JsonValueKind.Object
            )
            {
                throw new InvalidOperationException(
                    "Secret payload is not a JSON " +
                    "object/dictionary.");
            }

            if (
                string.IsNullOrWhiteSpace(
                    keyOverride)
            )
            {
                throw new InvalidOperationException(
                    "A secret key is required.");
            }

            if (
                !root.TryGetProperty(
                    keyOverride,
                    out var valueElement)
            )
            {
                return null;
            }

            return valueElement.ValueKind switch
            {
                JsonValueKind.String =>
                    valueElement.GetString(),

                JsonValueKind.Number =>
                    valueElement.GetRawText(),

                JsonValueKind.True =>
                    "true",

                JsonValueKind.False =>
                    "false",

                JsonValueKind.Null =>
                    null,

                _ =>
                    valueElement.GetRawText()
            };
        }

        /*
         * =====================================================
         * SECRET-ID-BASED READS
         * =====================================================
         */

        public async Task<string?> GetSecretJsonAsync(
            string secretId,
            CancellationToken ct = default)
        {
            ValidateSecretId(secretId);

            if (
                Cache.TryGetValue(
                    secretId,
                    out var cached) &&
                cached.Expires >
                    DateTimeOffset.UtcNow
            )
            {
                return cached.Json;
            }

            try
            {
                var response =
                    await _client.GetSecretValueAsync(
                        new GetSecretValueRequest
                        {
                            SecretId =
                                secretId,

                            VersionStage =
                                "AWSCURRENT"
                        },
                        ct);

                var payload =
                    response.SecretString ??
                    (
                        response.SecretBinary != null
                            ? Convert.ToBase64String(
                                response
                                    .SecretBinary
                                    .ToArray())
                            : null
                    );

                if (payload != null)
                {
                    Cache[secretId] =
                        (
                            payload,
                            DateTimeOffset.UtcNow
                                .Add(_ttl)
                        );
                }

                return payload;
            }
            catch (
                ResourceNotFoundException)
            {
                return null;
            }
        }

        public async Task<T?> GetSecretAsync<T>(
            string secretId,
            CancellationToken ct = default)
        {
            var json =
                await GetSecretJsonAsync(
                    secretId,
                    ct);

            if (
                string.IsNullOrWhiteSpace(json)
            )
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(
                json,
                SerializerOptions);
        }

        /*
         * =====================================================
         * CREATE
         * =====================================================
         */

        public async Task<string> CreateSecretAsync<T>(
            string secretName,
            T value,
            CancellationToken ct = default)
        {
            ValidateSecretId(secretName);

            var secretJson =
                SerializeSecret(value);

            var response =
                await _client.CreateSecretAsync(
                    new CreateSecretRequest
                    {
                        Name =
                            secretName,

                        SecretString =
                            secretJson,

                        Description =
                            "Automation Portal login " +
                            "credential."
                    },
                    ct);

            /*
             * Cache under both the configured name and ARN,
             * because callers may persist either value.
             */
            Cache[secretName] =
                (
                    secretJson,
                    DateTimeOffset.UtcNow
                        .Add(_ttl)
                );

            if (
                !string.IsNullOrWhiteSpace(
                    response.ARN)
            )
            {
                Cache[response.ARN] =
                    (
                        secretJson,
                        DateTimeOffset.UtcNow
                            .Add(_ttl)
                    );
            }

            /*
             * Store the secret name in SQL. It remains stable
             * and works as SecretId for AWS SDK requests.
             */
            return secretName;
        }

        /*
         * =====================================================
         * UPDATE
         * =====================================================
         */

        public async Task UpdateSecretAsync<T>(
            string secretId,
            T value,
            CancellationToken ct = default)
        {
            ValidateSecretId(secretId);

            var secretJson =
                SerializeSecret(value);

            await _client.PutSecretValueAsync(
                new PutSecretValueRequest
                {
                    SecretId =
                        secretId,

                    SecretString =
                        secretJson,

                    VersionStages =
                        new List<string>
                        {
                            "AWSCURRENT"
                        }
                },
                ct);

            Cache[secretId] =
                (
                    secretJson,
                    DateTimeOffset.UtcNow
                        .Add(_ttl)
                );
        }

        /*
         * =====================================================
         * DELETE
         * =====================================================
         */

        public async Task DeleteSecretAsync(
            string secretId,
            bool forceDeleteWithoutRecovery = false,
            CancellationToken ct = default)
        {
            ValidateSecretId(secretId);

            var request =
                new DeleteSecretRequest
                {
                    SecretId =
                        secretId,

                    ForceDeleteWithoutRecovery =
                        forceDeleteWithoutRecovery
                };

            /*
             * AWS accepts a 7-30 day recovery window.
             * Use seven days for normal credential deletion.
             */
            if (!forceDeleteWithoutRecovery)
            {
                request.RecoveryWindowInDays = 7;
            }

            await _client.DeleteSecretAsync(
                request,
                ct);

            Cache.TryRemove(
                secretId,
                out _);
        }

        /*
         * =====================================================
         * HELPERS
         * =====================================================
         */

        private static string SerializeSecret<T>(
            T value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(
                    nameof(value));
            }

            return JsonSerializer.Serialize(
                value,
                SerializerOptions);
        }

        private static void ValidateSecretId(
            string secretId)
        {
            if (
                string.IsNullOrWhiteSpace(
                    secretId)
            )
            {
                throw new ArgumentException(
                    "A Secrets Manager secret ID " +
                    "or name is required.",
                    nameof(secretId));
            }
        }
    }
}
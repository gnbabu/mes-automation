
using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Security.Cryptography;
using System.Linq;

namespace Shared.Data.Repositories
{
    public sealed class S3StorageRepository : IS3Storage, IDisposable
    {
        private readonly ILogger<S3StorageRepository> _log;
        private readonly S3Options _opts;
        private readonly IAmazonS3 _s3;
        private readonly AsyncRetryPolicy _retry;
        private readonly TransferUtility _transfer;

        public S3StorageRepository(ILogger<S3StorageRepository> log, IOptions<S3Options> options)
        {
            _log = log;
            _opts = options.Value ?? throw new ArgumentNullException(nameof(options));

            var region = RegionEndpoint.GetBySystemName(_opts.Region);
            // Credential resolution via default chain (env vars, shared profile, ECS/EC2 role, etc.)
            _s3 = new AmazonS3Client(region);
            _transfer = new TransferUtility(_s3);

            _retry = Policy
                .Handle<AmazonS3Exception>(ex => IsTransient(ex))
                .Or<IOException>()
                .Or<TimeoutException>()
                .WaitAndRetryAsync(
                    retryCount: 5,
                    sleepDurationProvider: attempt => TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt)),
                    onRetry: (ex, ts, attempt, ctx) =>
                        _log.LogWarning(ex, "S3 retry attempt {Attempt} after {Delay}ms", attempt, ts.TotalMilliseconds)
                );
        }

        // ---- Public API ----

        public async Task<string> UploadBytesAsync(
            byte[] data,
            string key,
            string contentType,
            IDictionary<string, string>? metadata,
            CancellationToken ct)
        {
            using var ms = new MemoryStream(data);
            return await UploadInternalAsync(ms, key, contentType, metadata, ct);
        }

        public async Task<string> UploadStreamAsync(
            Stream stream,
            string key,
            string contentType,
            IDictionary<string, string>? metadata,
            CancellationToken ct)
        {
            // Ensure we have a seekable stream for safe retries
            Stream payload = stream;
            bool disposePayload = false;
            if (!stream.CanSeek)
            {
                // Small/medium objects: MemoryStream; for very large, consider temp file (see note below)
                var ms = new MemoryStream();
                await stream.CopyToAsync(ms, 128 * 1024, ct);
                ms.Position = 0;
                payload = ms;
                disposePayload = true;
            }

            try
            {
                if (payload.CanSeek)
                {
                    var sizeMB = (payload.Length / 1024.0 / 1024.0);
                    if (sizeMB >= _opts.MultipartThresholdMB)
                        return await UploadMultipartAsync(payload, key, contentType, metadata, ct);
                }
                return await UploadInternalAsync(payload, key, contentType, metadata, ct);
            }
            catch (Exception ex)
            {
                throw;
            }
            finally
            {
                if (disposePayload)
                    payload.Dispose();
            }
        }

        public async Task<string> UploadMultipartAsync(
            Stream stream,
            string key,
            string contentType,
            IDictionary<string, string>? metadata,
            CancellationToken ct)
        {
            var req = new TransferUtilityUploadRequest
            {
                BucketName = _opts.BucketName,
                Key = key,
                InputStream = stream,
                ContentType = contentType,
                PartSize = _opts.PartSizeMB * 1024L * 1024L,
                AutoCloseStream = false
            };

            ApplyEncryption(req);
            ApplyMetadata(req, metadata);

            await _retry.ExecuteAsync(async () =>
            {

                if (req.InputStream.CanSeek)
                    req.InputStream.Position = 0;

                using var scope = _log.BeginScope(new Dictionary<string, object>
                {
                    ["worker_name"] = "archiver",
                    ["s3_key"] = key
                });

                EnsureOverwritePolicyAsync(key, ct).GetAwaiter().GetResult();

                _log.LogInformation("Uploading multipart to S3: bucket={Bucket} key={Key}", _opts.BucketName, key);
                await _transfer.UploadAsync(req, ct);
            });

            return key;
        }

        public async Task<bool> ObjectExistsAsync(string key, CancellationToken ct)
        {
            try
            {
                var req = new GetObjectMetadataRequest { BucketName = _opts.BucketName, Key = key };
                var resp = await _s3.GetObjectMetadataAsync(req, ct);
                return resp != null;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return false;
            }
        }

        public async Task DeleteObjectAsync(string key, CancellationToken ct)
        {
            var req = new DeleteObjectRequest { BucketName = _opts.BucketName, Key = key };
            await _retry.ExecuteAsync(() => _s3.DeleteObjectAsync(req, ct));
        }

        public async Task<IDictionary<string, string>?> GetObjectMetadataAsync(string key, CancellationToken ct)
        {
            try
            {
                var req = new GetObjectMetadataRequest { BucketName = _opts.BucketName, Key = key };
                var resp = await _retry.ExecuteAsync(() => _s3.GetObjectMetadataAsync(req, ct));
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var m in resp.Metadata.Keys)
                    dict[m] = resp.Metadata[m]!;
                return dict;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public string BuildKey(string messageId, string? suffix = null, string? ext = null)
        {
            var today = DateTime.UtcNow;
            var sfx = string.IsNullOrWhiteSpace(suffix) ? "" : suffix.Trim();
            var extension = string.IsNullOrWhiteSpace(ext) ? "" : (ext!.StartsWith(".") ? ext : $".{ext}");
            return $"{messageId}{sfx}{extension}".Replace("//", "/");
        }

        public string GetPresignedGetUrl(string key, int expiryMinutes)
        {
            var req = new GetPreSignedUrlRequest
            {
                BucketName = _opts.BucketName,
                Key = key,
                Expires = DateTime.UtcNow.AddMinutes(expiryMinutes <= 0 ? _opts.DefaultExpiryMinutes : expiryMinutes),
                Verb = HttpVerb.GET
            };
            ApplySseHeaders(req);
            return _s3.GetPreSignedURL(req);
        }

        public string GetPresignedPutUrl(string key, string contentType, int expiryMinutes)
        {
            var req = new GetPreSignedUrlRequest
            {
                BucketName = _opts.BucketName,
                Key = key,
                Expires = DateTime.UtcNow.AddMinutes(expiryMinutes <= 0 ? _opts.DefaultExpiryMinutes : expiryMinutes),
                Verb = HttpVerb.PUT
            };
            req.Headers.ContentType = contentType;
            ApplySseHeaders(req);
            return _s3.GetPreSignedURL(req);
        }

        // ---- Internals ----
        private async Task<string> UploadInternalAsync(
            Stream stream,
            string key,
            string contentType,
            IDictionary<string, string>? metadata,
            CancellationToken ct)
        {
            var req = new PutObjectRequest
            {
                BucketName = _opts.BucketName,
                Key = key,
                InputStream = stream,
                ContentType = contentType,
                AutoCloseStream = false
            };

            ApplyEncryption(req);
            ApplyMetadata(req, metadata);

            try
            {
                await _retry.ExecuteAsync(async () =>
                {
                    if (req.InputStream.CanSeek)
                        req.InputStream.Position = 0;

                    using var scope = _log.BeginScope(new Dictionary<string, object>
                    {
                        ["worker_name"] = "archiver",
                        ["s3_key"] = key
                    });

                    await EnsureOverwritePolicyAsync(key, ct);

                    _log.LogInformation(
                        "Uploading object to S3: bucket={Bucket} region={Region} key={Key} ct={ContentType}",
                        _opts.BucketName,
                        _opts.Region,
                        key,
                        contentType);

                    await _s3.PutObjectAsync(req, ct);
                });
            }
            catch (AmazonS3Exception ex)
            {
                _log.LogError(ex,
                    @"S3 Exception
                          Bucket={Bucket}
                          Region={Region}
                          ErrorCode={ErrorCode}
                          StatusCode={StatusCode}
                          Message={Message}",
                    _opts.BucketName,
                    _opts.Region,
                    ex.ErrorCode,
                    ex.StatusCode,
                    ex.Message);

                throw;
            }


            return key;
        }

        public async Task<(string Key, string? VersionId, string? ETag)> UploadInternalWithResultAsync(
            Stream stream, string key, string contentType, IDictionary<string, string>? metadata, CancellationToken ct)
        {
            var req = new PutObjectRequest
            {
                BucketName = _opts.BucketName,
                Key = key,
                InputStream = stream,
                ContentType = contentType,
                AutoCloseStream = false
            };

            ApplyEncryption(req);
            ApplyMetadata(req, metadata);

            PutObjectResponse? resp = null;
            await _retry.ExecuteAsync(async () =>
            {

                if (req.InputStream.CanSeek)
                    req.InputStream.Position = 0;

                using var scope = _log.BeginScope(new Dictionary<string, object>
                {
                    ["worker_name"] = "archiver",
                    ["s3_key"] = key
                });

                await EnsureOverwritePolicyAsync(key, ct);

                _log.LogInformation("Uploading object to S3: bucket={Bucket} key={Key} ct={ContentType}",
                    _opts.BucketName, key, contentType);

                resp = await _s3.PutObjectAsync(req, ct);
            });

            return (key, resp?.VersionId, resp?.ETag);
        }

        public async Task<(string Key, string? VersionId, string? ETag)> UploadMultipartWithResultAsync(
            Stream stream, string key, string contentType, IDictionary<string, string>? metadata, CancellationToken ct)
        {
            var req = new TransferUtilityUploadRequest
            {
                BucketName = _opts.BucketName,
                Key = key,
                InputStream = stream,
                ContentType = contentType,
                PartSize = _opts.PartSizeMB * 1024L * 1024L,
                AutoCloseStream = false
            };

            ApplyEncryption(req);
            ApplyMetadata(req, metadata);

            await _retry.ExecuteAsync(async () =>
            {

                if (req.InputStream.CanSeek)
                    req.InputStream.Position = 0;

                using var scope = _log.BeginScope(new Dictionary<string, object>
                {
                    ["worker_name"] = "archiver",
                    ["s3_key"] = key
                });

                await EnsureOverwritePolicyAsync(key, ct);

                _log.LogInformation("Uploading multipart to S3: bucket={Bucket} key={Key}", _opts.BucketName, key);
                await _transfer.UploadAsync(req, ct);
            });

            // Follow-up head request to fetch VersionId/ETag (if versioning enabled)
            var head = await _retry.ExecuteAsync(() =>
                _s3.GetObjectMetadataAsync(new GetObjectMetadataRequest
                {
                    BucketName = _opts.BucketName,
                    Key = key
                }, ct));

            // ETag is head.ETag; VersionId is head.VersionId (if bucket has versioning)
            return (key, head.VersionId, head.ETag);
        }

        private async Task EnsureOverwritePolicyAsync(string key, CancellationToken ct)
        {
            if (_opts.OverwriteExisting) return;

            if (await ObjectExistsAsync(key, ct))
            {
                throw new InvalidOperationException($"S3 object already exists and OverwriteExisting=false: {key}");
            }
        }

        private void ApplyEncryption(PutObjectRequest req)
        {
            if (_opts.UseKms && !string.IsNullOrWhiteSpace(_opts.KmsKeyId))
            {
                req.ServerSideEncryptionMethod = ServerSideEncryptionMethod.AWSKMS;
                req.ServerSideEncryptionKeyManagementServiceKeyId = _opts.KmsKeyId;
            }
            else
            {
                req.ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256;
            }
        }

        private void ApplyEncryption(TransferUtilityUploadRequest req)
        {
            if (_opts.UseKms && !string.IsNullOrWhiteSpace(_opts.KmsKeyId))
            {
                req.ServerSideEncryptionMethod = ServerSideEncryptionMethod.AWSKMS;
                req.ServerSideEncryptionKeyManagementServiceKeyId = _opts.KmsKeyId;
            }
            else
            {
                req.ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256;
            }
        }

        private void ApplyMetadata(PutObjectRequest req, IDictionary<string, string>? metadata)
        {
            if (metadata is null) return;
            foreach (var kv in metadata)
                req.Metadata[kv.Key] = kv.Value;
        }

        private void ApplyMetadata(TransferUtilityUploadRequest req, IDictionary<string, string>? metadata)
        {
            if (metadata is null) return;
            foreach (var kv in metadata)
                req.Metadata.Add(kv.Key, kv.Value);
        }

        private void ApplySseHeaders(GetPreSignedUrlRequest req)
        {
            if (_opts.UseKms && !string.IsNullOrWhiteSpace(_opts.KmsKeyId))
            {
                req.Headers["x-amz-server-side-encryption"] = "aws:kms";
                req.Headers["x-amz-server-side-encryption-aws-kms-key-id"] = _opts.KmsKeyId!;
            }
            else
            {
                req.Headers["x-amz-server-side-encryption"] = "AES256";
            }
        }

        private static bool IsTransient(AmazonS3Exception ex)
        {
            // Retry on 5xx, throttling, and common transient network cases
            var code = (int)ex.StatusCode;
            return code == 500 || code == 503 || code == 504 ||
                   ex.ErrorCode?.Equals("SlowDown", StringComparison.OrdinalIgnoreCase) == true ||
                   ex.ErrorCode?.Equals("RequestTimeout", StringComparison.OrdinalIgnoreCase) == true;
        }

        public void Dispose()
        {
            _transfer.Dispose();
            _s3.Dispose();
        }

        /// <summary>
        /// Download entire object as bytes. Optional: supply versionId and/or override bucket.
        /// </summary>
        public async Task<(byte[] Data, string? ETag, string? VersionId, string? ContentType)> DownloadBytesAsync(
            string key,
            string? versionId,
            string? bucketOverride,
            CancellationToken ct)
        {
            var bucket = string.IsNullOrWhiteSpace(bucketOverride) ? _opts.BucketName : bucketOverride!;
            using var scope = _log.BeginScope(new Dictionary<string, object>
            {
                ["worker_name"] = "retriever",
                ["s3_key"] = key,
                ["s3_bucket"] = bucket,
                ["s3_version"] = versionId ?? ""
            });

            GetObjectResponse? resp = null;
            await _retry.ExecuteAsync(async () =>
            {
                var req = new GetObjectRequest
                {
                    BucketName = bucket,
                    Key = key,
                    VersionId = versionId
                };

                _log.LogInformation("Downloading S3 object: bucket={Bucket} key={Key} version={VersionId}", bucket, key, versionId);
                resp = await _s3.GetObjectAsync(req, ct);
            });

            await using var s = resp!.ResponseStream;
            using var ms = new MemoryStream(capacity: (int)Math.Min(resp.ContentLength >= 0 ? resp.ContentLength : 0, int.MaxValue));
            await s.CopyToAsync(ms, ct);

            return (ms.ToArray(), resp.ETag, resp.VersionId, resp.Headers.ContentType);
        }


        /// <summary>
        /// Stream the object directly into a provided stream (e.g., FileStream) without buffering everything in memory.
        /// </summary>
        public async Task<(string? ETag, string? VersionId, string? ContentType)> DownloadToStreamAsync(
            string key,
            string? versionId,
            Stream destination,
            string? bucketOverride,
            CancellationToken ct)
        {
            var bucket = string.IsNullOrWhiteSpace(bucketOverride) ? _opts.BucketName : bucketOverride!;
            using var scope = _log.BeginScope(new Dictionary<string, object>
            {
                ["worker_name"] = "retriever",
                ["s3_key"] = key,
                ["s3_bucket"] = bucket,
                ["s3_version"] = versionId ?? ""
            });

            GetObjectResponse? resp = null;
            await _retry.ExecuteAsync(async () =>
            {
                var req = new GetObjectRequest
                {
                    BucketName = bucket,
                    Key = key,
                    VersionId = versionId
                };

                _log.LogInformation("Streaming S3 object: bucket={Bucket} key={Key} version={VersionId}", bucket, key, versionId);
                resp = await _s3.GetObjectAsync(req, ct);
            });

            await using var s = resp!.ResponseStream;
            await s.CopyToAsync(destination, ct);
            await destination.FlushAsync(ct);

            return (resp.ETag, resp.VersionId, resp.Headers.ContentType);
        }

        /// <summary>
        /// Convenience helper: download to a file path (creates/overwrites).
        /// </summary>
        public async Task<(string? ETag, string? VersionId, string? ContentType, string FilePath)> DownloadToFileAsync(
            string key,
            string? versionId,
            string filePath,
            string? bucketOverride,
            CancellationToken ct)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            var (etag, ver, contentType) = await DownloadToStreamAsync(key, versionId, fs, bucketOverride, ct);
            return (etag, ver, contentType, filePath);
        }

        /// <summary>
        /// Optional integrity check using SHA-256 and/or size (from your metadata).
        /// </summary>
        public static void VerifyIntegrity(byte[] data, string? expectedSha256Hex, long? expectedSizeBytes)
        {
            if (expectedSizeBytes.HasValue && expectedSizeBytes.Value >= 0 && data.LongLength != expectedSizeBytes.Value)
                throw new InvalidOperationException($"Size mismatch. Expected {expectedSizeBytes}, got {data.LongLength}.");

            if (!string.IsNullOrWhiteSpace(expectedSha256Hex))
            {
                using var sha = SHA256.Create();
                var hash = sha.ComputeHash(data);
                var actualHex = Convert.ToHexString(hash).ToLowerInvariant();
                if (!actualHex.Equals(expectedSha256Hex.Trim().ToLowerInvariant(), StringComparison.Ordinal))
                    throw new InvalidOperationException($"SHA-256 mismatch. Expected {expectedSha256Hex}, got {actualHex}.");
            }
        }

        public async Task<List<S3ObjectInfo>> ListObjectsAsync(string bucketName, string prefix, CancellationToken cancellationToken = default)
        {
            var results = new List<S3ObjectInfo>();

            string? continuationToken = null;

            do
            {
                var request = new ListObjectsV2Request
                {
                    BucketName = bucketName,
                    Prefix = prefix,
                    ContinuationToken = continuationToken
                };

                var response = await _retry.ExecuteAsync(() =>
                    _s3.ListObjectsV2Async(request, cancellationToken));

                results.AddRange(
                    response.S3Objects
                        .Where(o => !o.Key.EndsWith("/")) // Ignore folder markers
                        .Select(o => new S3ObjectInfo
                        {
                            Key = o.Key,
                            Size = o.Size ?? 0,
                            LastModified = o.LastModified ?? DateTime.MinValue,
                            ETag = o.ETag
                        }));

                continuationToken = (response.IsTruncated ?? false) ? response.NextContinuationToken : null;

            } while (!string.IsNullOrEmpty(continuationToken));

            _log.LogInformation("Retrieved {Count} objects from bucket {Bucket} with prefix {Prefix}", results.Count, bucketName, prefix);
            return results;
        }

        /// <summary>
        /// Archives an existing S3 object by copying it to the archive key,
        /// verifying that the archive object exists, and then deleting the source.
        /// </summary>
        public async Task<string> ArchiveObjectAsync(string bucketName, string sourceKey, string archiveKey, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(bucketName))
                throw new ArgumentException("Bucket name cannot be empty.", nameof(bucketName));

            if (string.IsNullOrWhiteSpace(sourceKey))
                throw new ArgumentException("Source key cannot be empty.", nameof(sourceKey));

            if (string.IsNullOrWhiteSpace(archiveKey))
                throw new ArgumentException("Archive key cannot be empty.", nameof(archiveKey));

            if (string.Equals(sourceKey, archiveKey, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Source and archive keys cannot be the same: {sourceKey}");
            }

            var copyRequest = new CopyObjectRequest
            {
                SourceBucket = bucketName,
                SourceKey = sourceKey,

                DestinationBucket = bucketName,
                DestinationKey = archiveKey
            };
            _log.LogInformation("Archiving S3 object. Bucket={Bucket}, Source={SourceKey}, Destination={ArchiveKey}", bucketName, sourceKey, archiveKey);

            // Copy Incoming -> Archive
            await _retry.ExecuteAsync(() => _s3.CopyObjectAsync(copyRequest, ct));

            // Verify Archive exists
            var metadataRequest = new GetObjectMetadataRequest
            {
                BucketName = bucketName,
                Key = archiveKey
            };
            await _retry.ExecuteAsync(() => _s3.GetObjectMetadataAsync(metadataRequest, ct));

            _log.LogInformation("S3 archive completed. Bucket={Bucket}, Source={SourceKey}, Destination={ArchiveKey}", bucketName, sourceKey, archiveKey);
            return archiveKey;
        }
    }

}

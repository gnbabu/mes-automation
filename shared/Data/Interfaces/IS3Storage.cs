using Shared.Data.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{

    public interface IS3Storage
    {
        Task<string> UploadBytesAsync(
            byte[] data,
            string key,
            string contentType,
            IDictionary<string, string>? metadata,
            CancellationToken ct);

        Task<string> UploadStreamAsync(
            Stream stream,
            string key,
            string contentType,
            IDictionary<string, string>? metadata,
            CancellationToken ct);

        Task<string> UploadMultipartAsync(
            Stream stream,
            string key,
            string contentType,
            IDictionary<string, string>? metadata,
            CancellationToken ct);

        Task<bool> ObjectExistsAsync(string key, CancellationToken ct);
        Task DeleteObjectAsync(string key, CancellationToken ct);
        Task<IDictionary<string, string>?> GetObjectMetadataAsync(string key, CancellationToken ct);

        string BuildKey(string messageId, string? suffix = null, string? ext = null); // yyyy/MM/dd/{messageId}{suffix}.{ext}

        string GetPresignedGetUrl(string key, int expiryMinutes);
        string GetPresignedPutUrl(string key, string contentType, int expiryMinutes);

        Task<(byte[] Data, string? ETag, string? VersionId, string? ContentType)> DownloadBytesAsync(
            string key, string? versionId, string? bucketOverride, CancellationToken ct);

        Task<(string? ETag, string? VersionId, string? ContentType)> DownloadToStreamAsync(
            string key, string? versionId, Stream destination, string? bucketOverride, CancellationToken ct);

        Task<(string? ETag, string? VersionId, string? ContentType, string FilePath)> DownloadToFileAsync(
            string key, string? versionId, string filePath, string? bucketOverride, CancellationToken ct);

        Task<List<S3ObjectInfo>> ListObjectsAsync(string bucketName, string prefix, CancellationToken cancellationToken = default);

        Task<string> ArchiveObjectAsync(string bucketName, string sourceKey, string archiveKey, CancellationToken ct);
    }
}

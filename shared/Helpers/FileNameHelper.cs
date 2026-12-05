using System;
using System.Buffers;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Shared.Helpers
{
    public static class FileNameHelper
    {
        // Use only safe characters for file names
        private static readonly Regex UnsafeChars = new(@"[^a-zA-Z0-9_\-\.]", RegexOptions.Compiled);


        private static readonly Regex _leadingHexPrefix = new(
             pattern: @"^(?:[A-Fa-f0-9]{32}_)+",
             options: RegexOptions.Compiled);


        public static string CreateUniqueJsonFileName(string? messageId = null, DateTime? clockUtc = null)
        {
            var now = clockUtc ?? DateTime.UtcNow;
            var ts = now.ToString("yyyyMMddHHmmssfff"); // sortable timestamp
            var baseId = string.IsNullOrWhiteSpace(messageId)
                ? Guid.NewGuid().ToString("N")
                : messageId.Trim();

            baseId = UnsafeChars.Replace(baseId, "_");  // sanitize

            return $"{ts}-{baseId}.json";
        }

        public static string GuessContentType(string ext)
        {
            if (string.IsNullOrWhiteSpace(ext)) return "application/octet-stream";
            ext = ext.ToLowerInvariant();
            return ext switch
            {
                ".json" => "application/json",
                ".xml" => "application/xml",
                ".csv" => "text/csv",
                ".txt" => "text/plain",
                ".pdf" => "application/pdf",
                _ => "application/octet-stream"
            };
        }

        public static async Task<string> ComputeSha256HexAsync(Stream stream, CancellationToken ct)
        {
            using var sha = SHA256.Create();
            var buffer = ArrayPool<byte>.Shared.Rent(256 * 1024);
            try
            {
                int read;
                while ((read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
                {
                    sha.TransformBlock(buffer, 0, read, null, 0);
                }
                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                return Convert.ToHexString(sha.Hash!).ToLowerInvariant();
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        public static string BeforeFirstUnderscore(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value ?? string.Empty;

            int idx = value.IndexOf('_');
            return idx >= 0 ? value.Substring(0, idx) : value;
        }

        public static string RemoveLeadingHexPrefixes(string filePathOrName)
        {
            var name = Path.GetFileName(filePathOrName); // strip any path portion
            if (string.IsNullOrWhiteSpace(name))
                return name ?? string.Empty;

            // Trim spaces first to avoid false negatives when filenames contain padding.
            name = name.Trim();

            // Remove all leading "32-hex + _" segments.
            var cleaned = _leadingHexPrefix.Replace(name, string.Empty);

            // If something went wrong and we stripped everything, fall back to original.
            return string.IsNullOrEmpty(cleaned) ? name : cleaned;
        }

    }

}

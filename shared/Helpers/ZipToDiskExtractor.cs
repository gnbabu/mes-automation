using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Shared.Helpers
{
    public enum FlattenNamingStrategy
    {
        NameOnly,            // e.g., invoice.pdf
        NameWithPathHash,    // e.g., invoice_3F2A9C.pdf
        NameWithPathSegments // e.g., clientA_2024_invoice.pdf (configurable segment count)
    }

    public sealed class ZipExtractDiskResult
    {
        public List<string> PdfPaths { get; } = new();
        public List<string> XmlPaths { get; } = new();
        public int TotalEntriesScanned { get; internal set; }
        public int FilesWritten { get; internal set; }
        public int CollisionsResolved { get; internal set; }

        /// <summary>The final folder where files were written: OutputRootFolder/ZipFolderName</summary>
        public string? OutputFolder { get; internal set; }

        /// <summary>If CreateZipBundle=true, path to the bundle zip (OutputRootFolder or BundleOutputFolder)/{ZipFolderName}.zip.</summary>
        public string? BundleZipPath { get; internal set; }
    }

    public sealed class ZipFlattenOptions
    {
        /// <summary>Root folder under which a per-zip folder will be created.</summary>
        public string OutputRootFolder { get; init; } = "";

        /// <summary>
        /// Optional override for the per-zip folder name. If null/empty, it will be derived
        /// from the provided zipIdentifier (typically S3 key or file name) by stripping the extension.
        /// </summary>
        public string? ZipFolderNameOverride { get; init; }

        /// <summary>How to name files when flattening (to avoid collisions).</summary>
        public FlattenNamingStrategy NamingStrategy { get; init; } = FlattenNamingStrategy.NameOnly;

        /// <summary>Used only for NameWithPathSegments: how many trailing segments to prefix.</summary>
        public int SegmentCount { get; init; } = 2;

        /// <summary>Buffer size for streaming (bytes). Default 128KB.</summary>
        public int CopyBufferSize { get; init; } = 1024 * 128;

        // ---------- NEW (bundling options) ----------
        /// <summary>If true, re-zip the per-zip output folder after extraction completes.</summary>
        public bool CreateZipBundle { get; init; } = true;

        /// <summary>Optional: where to place the bundle .zip. If null, uses OutputRootFolder.</summary>
        public string? BundleOutputFolder { get; init; }

        /// <summary>Compression level for the bundle. PDFs don't compress much; Fastest is fine.</summary>
        public CompressionLevel BundleCompressionLevel { get; init; } = CompressionLevel.Fastest;

        /// <summary>If true and the bundle zip already exists, overwrite it. If false, a timestamp is appended.</summary>
        public bool OverwriteBundleZip { get; init; } = false;

        /// <summary>If true, deletes the extracted per-zip folder after the bundle is created successfully.</summary>
        public bool DeleteExtractedFolderAfterZip { get; init; } = false;
        // -------------------------------------------
    }

    public static class ZipToFlatDiskExtractor
    {
        /// <summary>
        /// Extracts all .pdf and .xml entries from an in-memory ZIP into a single folder named after the ZIP,
        /// then (optionally) creates a ZIP bundle of that folder.
        /// - Final folder: OutputRootFolder / {ZipFolderName} / {flattened files}
        /// - No subfolders for PDFs/XMLs; both types are placed together in the per-zip folder.
        /// - Internal ZIP subfolders are not recreated; file names are flattened with collision mitigation.
        /// - If CreateZipBundle=true, bundle path is (BundleOutputFolder ?? OutputRootFolder) / {ZipFolderName}.zip
        /// - Cancellation-aware and path-safe.
        /// </summary>
        public static async Task<ZipExtractDiskResult> ExtractPdfsAndXmlsToZipFolderAsync(
            byte[] zipBytes,
            string zipIdentifier,
            ZipFlattenOptions options,
            CancellationToken ct = default)
        {
            if (zipBytes is null || zipBytes.Length == 0)
                throw new ArgumentException("zipBytes is null or empty.", nameof(zipBytes));

            if (string.IsNullOrWhiteSpace(options.OutputRootFolder))
                throw new ArgumentException("OutputRootFolder cannot be null/empty.", nameof(options.OutputRootFolder));

            if (string.IsNullOrWhiteSpace(zipIdentifier))
                throw new ArgumentException("zipIdentifier cannot be null/empty.", nameof(zipIdentifier));

            // Ensure root exists
            Directory.CreateDirectory(options.OutputRootFolder);

            // Determine the per-zip folder name
            var rawFolderName = !string.IsNullOrWhiteSpace(options.ZipFolderNameOverride)
                ? options.ZipFolderNameOverride!
                : DeriveFolderNameFromZipIdentifier(zipIdentifier);

            var safeFolderName = SanitizeDirectoryName(rawFolderName);
            if (string.IsNullOrWhiteSpace(safeFolderName))
                throw new InvalidOperationException("Could not derive a valid zip folder name.");

            // Final output folder for this zip
            var finalOutputFolder = Path.Combine(options.OutputRootFolder, safeFolderName);
            Directory.CreateDirectory(finalOutputFolder);

            var result = new ZipExtractDiskResult { OutputFolder = finalOutputFolder };

            using var ms = new MemoryStream(zipBytes, writable: false);
            using var archive = new ZipArchive(ms, ZipArchiveMode.Read, leaveOpen: false);

            foreach (var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();
                result.TotalEntriesScanned++;

                // Skip directories
                if (IsDirectory(entry))
                    continue;

                var ext = Path.GetExtension(entry.Name);
                if (string.IsNullOrWhiteSpace(ext))
                    continue;

                var isPdf = ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
                var isXml = ext.Equals(".xml", StringComparison.OrdinalIgnoreCase);
                if (!isPdf && !isXml)
                    continue;

                // Compute a flattened, collision-mitigated file name based on the ZIP internal path
                var flattenedFileName = GetFlattenedFileName(entry, options);

                // Final flat output path (no subfolders)
                var outPath = Path.Combine(finalOutputFolder, flattenedFileName);

                // Avoid clobbering existing files
                var uniquePath = EnsureUniquePath(outPath, out var collision);
                if (collision) result.CollisionsResolved++;

                // Stream entry to disk
                await using (var inStream = entry.Open())
                await using (var outStream = File.Create(uniquePath))
                {
                    await inStream.CopyToAsync(outStream, options.CopyBufferSize, ct).ConfigureAwait(false);
                }

                result.FilesWritten++;
                if (isPdf) result.PdfPaths.Add(uniquePath);
                else result.XmlPaths.Add(uniquePath);
            }

            // ---------- NEW: create bundle zip at the end ----------
            if (options.CreateZipBundle)
            {
                var bundleRoot = options.BundleOutputFolder ?? options.OutputRootFolder;
                Directory.CreateDirectory(bundleRoot);

                var bundleName = safeFolderName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                    ? safeFolderName
                    : $"{safeFolderName}.zip";

                var bundlePath = Path.Combine(bundleRoot, bundleName);

                // Ensure we are not trying to write the zip inside the folder being zipped
                var fullBundlePath = Path.GetFullPath(bundlePath);
                var fullExtracted = Path.GetFullPath(finalOutputFolder);
                if (fullBundlePath.StartsWith(fullExtracted + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    // If configured badly, redirect the bundle to the bundleRoot directly (sibling of extracted folder)
                    bundlePath = Path.Combine(bundleRoot, bundleName);
                }

                if (File.Exists(bundlePath) && !options.OverwriteBundleZip)
                {
                    var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
                    var baseName = Path.GetFileNameWithoutExtension(bundleName);
                    bundlePath = Path.Combine(bundleRoot, $"{baseName}_{stamp}.zip");
                }

                // ZipFile.CreateFromDirectory is synchronous; wrap in Task.Run to keep async surface
                await Task.Run(() =>
                {
                    if (options.OverwriteBundleZip && File.Exists(bundlePath))
                        File.Delete(bundlePath);

                    ZipFile.CreateFromDirectory(
                        sourceDirectoryName: finalOutputFolder,
                        destinationArchiveFileName: bundlePath,
                        compressionLevel: options.BundleCompressionLevel,
                        includeBaseDirectory: false);
                }, ct).ConfigureAwait(false);

                result.BundleZipPath = bundlePath;

                // Optionally delete extracted folder after bundling
                if (options.DeleteExtractedFolderAfterZip)
                {
                    // Best-effort cleanup
                    try
                    {
                        Directory.Delete(finalOutputFolder, recursive: true);
                        result.OutputFolder = null; // it's gone
                    }
                    catch
                    {
                        // ignore cleanup failure
                    }
                }
            }
            // -------------------------------------------------------

            return result;
        }

        private static bool IsDirectory(ZipArchiveEntry entry)
            => entry.FullName.EndsWith("/", StringComparison.Ordinal)
               || (entry.Length == 0 && string.IsNullOrEmpty(entry.Name));

        private static string GetFlattenedFileName(ZipArchiveEntry entry, ZipFlattenOptions options)
        {
            // entry.FullName is the path inside ZIP (e.g., "clientA/2024/Jan/invoice.pdf")
            // entry.Name is only "invoice.pdf"
            var name = entry.Name; // base name
            var ext = Path.GetExtension(name);
            var baseName = Path.GetFileNameWithoutExtension(name);

            switch (options.NamingStrategy)
            {
                case FlattenNamingStrategy.NameOnly:
                    return name;

                case FlattenNamingStrategy.NameWithPathHash:
                    {
                        //var hash = ShortPathHash(entry.FullName);
                        return $"{baseName}{ext}";
                    }

                case FlattenNamingStrategy.NameWithPathSegments:
                    {
                        // Take last N segments (excluding the file name) and prefix them
                        var segments = GetLastPathSegments(entry.FullName, options.SegmentCount);
                        if (segments.Length > 0)
                        {
                            var prefix = string.Join("_", segments);
                            // sanitize underscores and illegal chars
                            prefix = SanitizeFileName(prefix);
                            return $"{prefix}_{name}";
                        }
                        return name;
                    }

                default:
                    return name;
            }
        }

        private static string[] GetLastPathSegments(string zipFullName, int count)
        {
            if (count <= 0) return Array.Empty<string>();
            var normalized = zipFullName.Replace('\\', '/');
            var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length <= 1) return Array.Empty<string>(); // no folders, only the file
            var folderParts = parts[..^1]; // all except file
            if (folderParts.Length <= 0) return Array.Empty<string>();
            var take = Math.Min(count, folderParts.Length);
            var startIndex = folderParts.Length - take;
            var selected = new string[take];
            Array.Copy(folderParts, startIndex, selected, 0, take);
            for (int i = 0; i < selected.Length; i++)
                selected[i] = selected[i].Trim(); // basic trim
            return selected;
        }

        private static string ShortPathHash(string path)
        {
            // 12 hex chars (~48 bits) is enough to reduce collisions while keeping names short
            using var sha1 = SHA1.Create();
            var bytes = Encoding.UTF8.GetBytes(path);
            var hash = sha1.ComputeHash(bytes);
            return Convert.ToHexString(hash, 0, 6); // first 6 bytes -> 12 hex chars
        }

        private static string SanitizeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(name.Length);
            foreach (var ch in name)
            {
                sb.Append(Array.IndexOf(invalid, ch) >= 0 ? '_' : ch);
            }
            // collapse spaces/slashes if any leaked from logic
            return sb.ToString().Replace(' ', '_');
        }

        private static string SanitizeDirectoryName(string name)
        {
            // Same logic as SanitizeFileName but kept separate for clarity
            return SanitizeFileName(name);
        }

        private static string DeriveFolderNameFromZipIdentifier(string zipIdentifier)
        {
            // zipIdentifier can be "inbound/a/b/file.zip" or "file.zip"
            // Normalize separators and take the last segment
            var normalized = zipIdentifier.Replace('\\', '/');
            var lastPart = normalized;
            var idx = normalized.LastIndexOf('/');
            if (idx >= 0 && idx < normalized.Length - 1)
                lastPart = normalized[(idx + 1)..];

            // Strip extension
            var withoutExt = Path.GetFileNameWithoutExtension(lastPart);
            if (string.IsNullOrWhiteSpace(withoutExt))
                withoutExt = lastPart; // fallback

            return withoutExt;
        }

        private static string EnsureUniquePath(string path, out bool collisionResolved)
        {
            collisionResolved = false;
            if (!File.Exists(path)) return path;

            collisionResolved = true;
            var dir = Path.GetDirectoryName(path)!;
            var name = Path.GetFileNameWithoutExtension(path);
            var ext = Path.GetExtension(path);
            var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");

            var candidate = Path.Combine(dir, $"{name}_{stamp}{ext}");
            if (!File.Exists(candidate)) return candidate;

            return Path.Combine(dir, $"{name}_{stamp}_{Guid.NewGuid():N}{ext}");
        }
    }
}
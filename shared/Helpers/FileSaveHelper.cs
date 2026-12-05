using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{
    public static class FileSaveHelper
    {
        /// <summary>
        /// Saves the given text as a file, using UTF-8 (no BOM) by default.
        /// Internally reuses SaveStreamAsync for atomic write/replace semantics.
        /// </summary>
        public static Task<string> SaveTextAsync(
            string text,
            string destFolder,
            string destFileName,
            bool overwrite = true,
            Encoding? encoding = null,
            ILogger? logger = null,
            CancellationToken ct = default)
        {
            if (text is null) throw new ArgumentNullException(nameof(text));
            encoding ??= new UTF8Encoding(encoderShouldEmitUTF8Identifier: false); // UTF-8, no BOM
            var bytes = encoding.GetBytes(text);
            var ms = new MemoryStream(bytes, writable: false);

            // Caller controls the stream lifetime via SaveStreamAsync; we pass a non-disposable MemoryStream
            return SaveStreamAsync(
                dataStream: ms,
                destFolder: destFolder,
                destFileName: destFileName,
                overwrite: overwrite,
                bufferSize: 128 * 1024,
                logger: logger,
                ct: ct);
        }

        /// <summary>
        /// Generates a yyyyMMdd/ and timestamp+GUID file name (e.g., 20260209-153015.123_abcd.xml)
        /// </summary>
        public static (string datedFolder, string fileName) BuildDatedPathAndName(
            string baseFolder,
            string queueName,
            string extension = ".xml")
        {
            var today = DateTime.UtcNow; // or local time if you prefer
            var datePart = today.ToString("yyyyMMdd");
            var timePart = today.ToString("yyyyMMdd-HHmmss.fff");
            var guidPart = Guid.NewGuid().ToString("N");

            //var datedFolder = Path.Combine(baseFolder, Sanitize(queueName), datePart);
            var datedFolder = Path.Combine(baseFolder);
            var fileName = $"{timePart}_{guidPart}{extension}";
            return (datedFolder, fileName);

            static string Sanitize(string s)
            {
                // Remove path-invalid chars from queue names to keep folder names valid
                var invalid = Path.GetInvalidFileNameChars();
                return new string(s.Where(c => !invalid.Contains(c)).ToArray());
            }
        }

        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _destLock = new();

        private static SemaphoreSlim GetDestLock(string finalPath) => _destLock.GetOrAdd(finalPath, _ => new SemaphoreSlim(1, 1));

        /// <summary>
        /// Saves a stream to a file using an atomic move (temp file -> final file).
        /// </summary>
        /// <param name="dataStream">Readable stream positioned at 0 (will reset if seekable).</param>
        /// <param name="destFolder">Destination directory (created if missing).</param>
        /// <param name="destFileName">Final file name (no directory part).</param>
        /// <param name="overwrite">If false, throws if the target exists.</param>
        /// <param name="bufferSize">Copy buffer size (default 128 KB).</param>
        /// <param name="logger">Optional logger for diagnostics.</param>
        /// <param name="ct">Cancellation token.</param>
        public static async Task<string> SaveStreamAsync(
            Stream dataStream,
            string destFolder,
            string destFileName,
            bool overwrite = true,
            int bufferSize = 128 * 1024,
            ILogger? logger = null,
            CancellationToken ct = default)
        {
            if (dataStream is null) throw new ArgumentNullException(nameof(dataStream));
            if (string.IsNullOrWhiteSpace(destFolder)) throw new ArgumentException("Destination folder is required.", nameof(destFolder));
            if (string.IsNullOrWhiteSpace(destFileName)) throw new ArgumentException("Destination file name is required.", nameof(destFileName));

            Directory.CreateDirectory(destFolder);
            

            var finalPath = Path.Combine(destFolder, destFileName);
            var destLock = GetDestLock(finalPath);
            await destLock.WaitAsync(ct);
            if (!overwrite && File.Exists(finalPath))
            {
                finalPath = GetUniqueFilePath(destFolder, destFileName);
                //throw new IOException($"Destination file already exists and overwrite=false: {finalPath}");
            }

            // Use a temp file in the same directory to make Move/Replace atomic within the volume.
            var tempPath = Path.Combine(destFolder, $".tmp-{Guid.NewGuid():N}-{destFileName}");

            try
            {
                // Reset stream position if possible.
                if (dataStream.CanSeek) dataStream.Position = 0;

                // Write to temp file with async I/O.
                await using (var outFs = new FileStream(
                    tempPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.Read,
                    bufferSize: bufferSize,
                    useAsync: true))
                {
                    // If you want to set attributes (e.g., hidden during write) you can do that after creation.
                    await dataStream.CopyToAsync(outFs, bufferSize, ct).ConfigureAwait(false);
                    await outFs.FlushAsync(ct).ConfigureAwait(false);
                }

                // Move temp -> final atomically.
                if (overwrite && File.Exists(finalPath))
                {
                    // Replace is atomic on supported platforms; fallback to Delete+Move if needed.
                    File.Delete(finalPath);
                }

                try
                {
                    File.Move(tempPath, finalPath);
                }
                catch (IOException)
                {
                    logger?.LogInformation("Another worker already saved the same file {FinalPath}", finalPath);
                    SafeDelete(tempPath);
                    return finalPath;
                }

                logger?.LogInformation("Saved stream to {FinalPath}", finalPath);
                return finalPath;
            }
            catch (OperationCanceledException)
            {
                logger?.LogWarning("Saving stream canceled. Cleaning up temp file: {TempPath}", tempPath);
                SafeDelete(tempPath);
                throw;
            }
            catch (Exception ex)
            {
                logger?.LogError(ex, "Failed to save stream to {FinalPath}. Cleaning up temp file.", finalPath);
                SafeDelete(tempPath);
                throw;
            }
            finally
            {
                // Caller owns dataStream disposal. If this helper owns it, dispose here.
                // dataStream?.Dispose(); // only if you own it
                destLock.Release();
            }

            static void SafeDelete(string path)
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { /* swallow */ }
            }
        }

        public static void MoveFileSafely(string source, string dest)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            if (File.Exists(dest)) File.Replace(source, dest, destinationBackupFileName: null);
            else File.Move(source, dest);
        }

        private static string GetUniqueFilePath(string directory, string fileName)
        {
            var baseName = Path.GetFileNameWithoutExtension(fileName);
            var ext = Path.GetExtension(fileName);
            var candidate = Path.Combine(directory, fileName);

            if (!File.Exists(candidate))
                return candidate;

            int counter = 1;
            string uniqueName;
            do
            {
                uniqueName = Path.Combine(directory, $"{baseName} ({counter}){ext}");
                counter++;
            } while (File.Exists(uniqueName));

            return uniqueName;
        }

    }

}

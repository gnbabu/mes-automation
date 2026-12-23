using Microsoft.Extensions.Configuration;
using Shared.Data.Interfaces;

namespace Shared.Data.Repositories
{
    public sealed class LocalStorageRepository : ILocalStorage
    {
        private readonly string _rootPath;

        public LocalStorageRepository(IConfiguration configuration)
        {
            var configuredPath =
                configuration["LocalStorage:RootPath"];

            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                throw new InvalidOperationException(
                    "LocalStorage:RootPath is not configured.");
            }

            _rootPath = Path.GetFullPath(configuredPath);

            Directory.CreateDirectory(_rootPath);
        }

        public async Task<string> UploadStreamAsync(
            Stream stream,
            string key,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(stream);

            var filePath = ResolvePath(key);

            var directory = Path.GetDirectoryName(filePath)!;

            Directory.CreateDirectory(directory);

            await using (var fileStream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync: true))
            {
                await stream.CopyToAsync(
                    fileStream,
                    cancellationToken);
            }

            return key.Replace('\\', '/');
        }

        public async Task<byte[]> DownloadBytesAsync(
            string storagePath,
            CancellationToken cancellationToken)
        {
            var filePath = ResolvePath(storagePath);

            return await File.ReadAllBytesAsync(
                filePath,
                cancellationToken);
        }

        public Task DeleteAsync(
            string storagePath,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var filePath = ResolvePath(storagePath);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            return Task.CompletedTask;
        }

        public Task<string> MoveAsync(
            string sourceKey,
            string destinationKey,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourcePath = ResolvePath(sourceKey);
            var destinationPath = ResolvePath(destinationKey);

            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException(
                    $"Source file not found: {sourceKey}");
            }

            var destinationDirectory =
                Path.GetDirectoryName(destinationPath)!;

            Directory.CreateDirectory(destinationDirectory);

            try
            {
                File.Move(
                    sourcePath,
                    destinationPath,
                    overwrite: false);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new UnauthorizedAccessException(
                    $"Unable to move local storage file. " +
                    $"Source: {sourcePath}. " +
                    $"Destination: {destinationPath}. " +
                    $"SourceExists: {File.Exists(sourcePath)}. " +
                    $"DestinationExists: {File.Exists(destinationPath)}.",
                    ex);
            }

            return Task.FromResult(
                destinationKey.Replace('\\', '/'));
        }

        private string ResolvePath(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException(
                    "Storage key is required.",
                    nameof(key));
            }

            if (Path.IsPathRooted(key))
            {
                throw new InvalidOperationException(
                    "Absolute storage paths are not allowed.");
            }

            var normalizedKey = key.Replace('\\', '/');

            var fullPath = Path.GetFullPath(
                Path.Combine(
                    _rootPath,
                    normalizedKey.Replace(
                        '/',
                        Path.DirectorySeparatorChar)));

            var rootWithSeparator =
                Path.TrimEndingDirectorySeparator(_rootPath)
                + Path.DirectorySeparatorChar;

            if (!fullPath.StartsWith(
                rootWithSeparator,
                OperatingSystem.IsWindows()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Storage path must remain within the configured root.");
            }

            return fullPath;
        }
    }
}
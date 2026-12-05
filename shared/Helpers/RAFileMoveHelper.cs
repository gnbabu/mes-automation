using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Extensions;
using Shared.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Helpers
{
    public sealed class RAFileMoveHelper : IRAFileMoveHelper
    {
        private readonly RAFileMoveOptions _options;
        private readonly ILogger<RAFileMoveHelper> _logger;
        private readonly IFileMoveEventPublisher _eventPublisher;

        public RAFileMoveHelper(
            IOptions<RAFileMoveOptions> options,
            ILogger<RAFileMoveHelper> logger,
            IFileMoveEventPublisher eventPublisher)
        {
            _options = options.Value;
            _logger = logger;
            _eventPublisher = eventPublisher;
        }

        public async Task MoveAllAsync(CancellationToken cancellationToken)
        {
            ValidateOptions();

            var searchOption = _options.IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;

            _logger.LogInformation("Starting file move. Source: {Source}, TargetRoot: {Target}, Pattern: {Pattern}, IncludeSubdirs: {SubDirs}",
                _options.SourceFolder, _options.BaseToProcessPath, _options.SearchPattern, _options.IncludeSubdirectories);

            // Lazily enumerate files to avoid memory blowups with millions of entries.
            IEnumerable<string> files = Directory.EnumerateFiles(_options.SourceFolder, _options.SearchPattern, searchOption);

            var batches = files.Batch(_options.BatchSize);

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = _options.MaxDegreeOfParallelism,
                CancellationToken = cancellationToken
            };

            await Parallel.ForEachAsync(
                batches,
                parallelOptions,
                async (batch, ct) => await ProcessBatchAsync(batch, ct));

            _logger.LogInformation("File move completed.");
        }

        private async Task ProcessBatchAsync(IEnumerable<string> batch, CancellationToken ct)
        {
            foreach (var filePath in batch)
            {
                ct.ThrowIfCancellationRequested();
                await MoveWithRetryAndPublishAsync(filePath, ct);
            }
        }

        private async Task MoveWithRetryAndPublishAsync(string sourceFilePath, CancellationToken ct)
        {
            var fileName = Path.GetFileName(sourceFilePath);

            // Resolve destination based on the prefix from the file name.
            var targetFolder = ResolveTargetFolder(fileName);
            var errorFolder = ResolveErrorFolder(fileName);
            Directory.CreateDirectory(targetFolder);
            Directory.CreateDirectory(errorFolder);

            var destinationPath = Path.Combine(targetFolder, fileName);
            var destinationErrorPath = Path.Combine(errorFolder, fileName);

            for (int attempt = 1; attempt <= _options.RetryCount; attempt++)
            {
                try
                {
                    // If destination already exists, treat as already processed
                    // (idempotency-friendly; adjust to your policy).
                    if (File.Exists(destinationPath))
                    {
                        _logger.LogInformation("Destination already exists for {File}. Moving to Error Folder.", fileName);

                        File.Move(sourceFilePath, destinationErrorPath, overwrite: true);

                        await PublishMovedEventAsync(fileName, sourceFilePath, destinationPath, ct);
                        return;
                    }

                    File.Move(sourceFilePath, destinationPath, overwrite: false);

                    await PublishMovedEventAsync(fileName, sourceFilePath, destinationPath, ct);
                    return;
                }
                catch (IOException ex) when (attempt < _options.RetryCount)
                {
                    _logger.LogWarning(ex, "Attempt {Attempt}/{Max} failed moving {File}. Retrying in {Delay}ms.",
                        attempt, _options.RetryCount, fileName, _options.RetryDelayMs);

                    await Task.Delay(_options.RetryDelayMs, ct);
                }
                catch (UnauthorizedAccessException ex) when (attempt < _options.RetryCount)
                {
                    _logger.LogWarning(ex, "Attempt {Attempt}/{Max} unauthorized for {File}. Retrying in {Delay}ms.",
                        attempt, _options.RetryCount, fileName, _options.RetryDelayMs);

                    await Task.Delay(_options.RetryDelayMs, ct);
                }
            }

            // Final failed attempt
            _logger.LogError("Failed to move file after {Max} attempts: {File}", _options.RetryCount, sourceFilePath);
        }

        private async Task PublishMovedEventAsync(string fileName, string sourcePath, string destinationPath, CancellationToken ct)
        {
            var evt = new FileMovedEvent
            {
                FileName = fileName,
                SourcePath = sourcePath,
                DestinationPath = destinationPath,
                MovedUtc = DateTime.UtcNow
            };

            await _eventPublisher.PublishFileMovedAsync(evt, ct);
        }

        private string ResolveTargetFolder(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new InvalidOperationException("File name was null or empty.");

            if (_options.FileNamePrefixLength <= 0 || fileName.Length < _options.FileNamePrefixLength)
                throw new InvalidOperationException($"File name '{fileName}' is shorter than configured prefix length ({_options.FileNamePrefixLength}).");

            var prefix = fileName.Substring(0, _options.FileNamePrefixLength);

            return Path.Combine(_options.BaseToProcessPath, RAFolderPathHelper.GetPlanName(prefix));
        }

        private string ResolveErrorFolder(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new InvalidOperationException("File name was null or empty.");

            if (_options.FileNamePrefixLength <= 0 || fileName.Length < _options.FileNamePrefixLength)
                throw new InvalidOperationException($"File name '{fileName}' is shorter than configured prefix length ({_options.FileNamePrefixLength}).");

            var prefix = fileName.Substring(0, _options.FileNamePrefixLength);

            return Path.Combine(_options.BaseErrorPath, RAFolderPathHelper.GetPlanName(prefix));
        }

        private void ValidateOptions()
        {
            // Validate config
            if (string.IsNullOrWhiteSpace(_options.SourceFolder))
                throw new InvalidOperationException("SourceFolder must be configured.");

            if (string.IsNullOrWhiteSpace(_options.BaseToProcessPath))
                throw new InvalidOperationException("BaseToProcessPath must be configured.");

            // Ensure Source exists (create if missing)
            if (!Directory.Exists(_options.SourceFolder))
            {
                _logger.LogInformation(
                    "SourceFolder '{Folder}' does not exist. Creating it.",
                    _options.SourceFolder);

                Directory.CreateDirectory(_options.SourceFolder);
            }

            // Ensure TargetRoot exists (create if missing)
            if (!Directory.Exists(_options.BaseToProcessPath))
            {
                _logger.LogInformation(
                    "TargetRootFolder '{Folder}' does not exist. Creating it.",
                    _options.BaseToProcessPath);

                Directory.CreateDirectory(_options.BaseToProcessPath);
            }

            // Numeric validations
            if (_options.BatchSize <= 0)
                throw new InvalidOperationException("BatchSize must be > 0.");

            if (_options.MaxDegreeOfParallelism <= 0)
                throw new InvalidOperationException("MaxDegreeOfParallelism must be > 0.");
        }
    }
}

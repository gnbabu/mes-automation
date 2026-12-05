using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace Shared.Common
{

    public sealed class StorageBootstrapper : IHostedService
    {
        private readonly ILogger<StorageBootstrapper> _log;
        private readonly IOptions<Shared.Options.QueueMessageStorageOptions> _opts;

        public StorageBootstrapper(
            ILogger<StorageBootstrapper> log,
            IOptions<Shared.Options.QueueMessageStorageOptions> opts)
        {
            _log = log;
            _opts = opts;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            var cfg = _opts.Value;
            if (string.IsNullOrWhiteSpace(cfg.BasePath))
            {
                _log.LogWarning("ConsumerStorage.BasePath is empty; skipping folder bootstrap.");
                return Task.CompletedTask;
            }

            try
            {
                // Ensure base directory exists
                Directory.CreateDirectory(cfg.BasePath);
                _log.LogInformation("Ensured base path: {BasePath}", cfg.BasePath);

                // Pre-create date tree if requested
                if (cfg.SubfolderStrategy == Shared.Options.SubfolderStrategy.Date && cfg.CreateDateTreeOnStartup)
                {
                    var today = DateTime.UtcNow;
                    var yearPath = Path.Combine(cfg.BasePath, today.Year.ToString(CultureInfo.InvariantCulture));
                    var monthPath = Path.Combine(yearPath, today.Month.ToString("00", CultureInfo.InvariantCulture));
                    var dayPath = Path.Combine(monthPath, today.Day.ToString("00", CultureInfo.InvariantCulture));

                    Directory.CreateDirectory(yearPath);
                    Directory.CreateDirectory(monthPath);
                    Directory.CreateDirectory(dayPath);

                    _log.LogInformation("Prepared date folders: {Year}/{Month}/{Day}", today.Year, today.Month, today.Day);
                }

                // Simple retention: delete old folders/files under BasePath
                if (cfg.RetentionDays > 0)
                {
                    var cutoff = DateTime.UtcNow.AddDays(-cfg.RetentionDays);
                    var dirInfo = new DirectoryInfo(cfg.BasePath);

                    foreach (var file in dirInfo.EnumerateFiles("*", SearchOption.AllDirectories))
                    {
                        if (file.LastWriteTimeUtc < cutoff)
                        {
                            try { file.Delete(); }
                            catch (Exception ex) { _log.LogDebug(ex, "Failed deleting file {File}", file.FullName); }
                        }
                    }
                    _log.LogInformation("Applied file retention (>{RetentionDays} days) under {BasePath}", cfg.RetentionDays, cfg.BasePath);
                }
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Storage bootstrap failed.");
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

}
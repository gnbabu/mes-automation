using Automation.Cleanup.Worker.Interfaces;
using Automation.Cleanup.Worker.Models;

using Microsoft.Extensions.Logging;

namespace Automation.Cleanup.Worker.Services
{
    public class CleanupService : ICleanupService
    {
        private readonly ILogger<CleanupService> _logger;

        public CleanupService(
            ILogger<CleanupService> logger)
        {
            _logger = logger;
        }

        public async Task ExecuteRuleAsync(
            CleanupRuleModel rule,
            CancellationToken cancellationToken)
        {
            switch (rule.CleanupType)
            {
                case "Folder":
                    CleanupFolders(rule);
                    break;

                case "File":
                    CleanupFiles(rule);
                    break;

                default:
                    _logger.LogWarning(
                        "Unsupported cleanup type {CleanupType}",
                        rule.CleanupType);
                    break;
            }

            await Task.CompletedTask;
        }

        private void CleanupFolders(
            CleanupRuleModel rule)
        {
            if (!Directory.Exists(rule.TargetPath))
            {
                _logger.LogWarning(
                    "Cleanup folder not found: {Folder}",
                    rule.TargetPath);

                return;
            }

            var cutoffDate =
                DateTime.Now.AddDays(
                    -rule.RetentionDays);

            foreach (var directory in
                     Directory.GetDirectories(
                         rule.TargetPath))
            {
                if (Directory.GetCreationTime(
                        directory) < cutoffDate)
                {
                    _logger.LogInformation(
                        "Deleting folder: {Folder}",
                        directory);

                    Directory.Delete(
                        directory,
                        true);
                }
            }
        }

        private void CleanupFiles(
            CleanupRuleModel rule)
        {
            if (!Directory.Exists(rule.TargetPath))
            {
                _logger.LogWarning(
                    "Cleanup folder not found: {Folder}",
                    rule.TargetPath);

                return;
            }

            var cutoffDate =
                DateTime.Now.AddDays(
                    -rule.RetentionDays);

            foreach (var file in
                     Directory.GetFiles(
                         rule.TargetPath))
            {
                if (File.GetCreationTime(
                        file) < cutoffDate)
                {
                    _logger.LogInformation(
                        "Deleting file: {File}",
                        file);

                    File.Delete(file);
                }
            }
        }
    }
}
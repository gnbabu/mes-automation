using Automation.Cleanup.Worker.Interfaces;
using Automation.Cleanup.Worker.Models;
using Automation.Cleanup.Worker.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Automation.Cleanup.Worker.Workers
{
    public class CleanupWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<CleanupWorker> _logger;

        public CleanupWorker(
            IServiceProvider serviceProvider,
            ILogger<CleanupWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "Cleanup Worker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope =
                        _serviceProvider.CreateScope();

                    var repository =
                        scope.ServiceProvider
                             .GetRequiredService<
                                 ICleanupRepository>();

                    var cacheService =
                        scope.ServiceProvider
                             .GetRequiredService<
                                 CleanupCacheService>();

                    var cleanupService =
                        scope.ServiceProvider
                             .GetRequiredService<
                                 ICleanupService>();

                    var rules =
                        await cacheService.GetRulesAsync();

                    foreach (var rule in rules)
                    {
                        if (!rule.IsActive)
                        {
                            continue;
                        }

                        if (rule.NextRunDateTime.HasValue &&
                            rule.NextRunDateTime >
                            DateTime.Now)
                        {
                            continue;
                        }

                        _logger.LogInformation(
                            "Executing cleanup rule: {RuleName}",
                            rule.RuleName);

                        await cleanupService.ExecuteRuleAsync(
                            rule,
                            stoppingToken);

                        var nextRun =
                            CalculateNextRun(
                                rule);

                        await repository.UpdateExecutionAsync(
                            rule.CleanupRuleId,
                            nextRun);

                        _logger.LogInformation(
                            "Cleanup rule completed: {RuleName}",
                            rule.RuleName);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Cleanup Worker failure.");
                }

                await Task.Delay(
                    TimeSpan.FromMinutes(5),
                    stoppingToken);
            }

            _logger.LogInformation(
                "Cleanup Worker stopped.");
        }

        private static DateTime CalculateNextRun(
            CleanupRuleModel rule)
        {
            var nextRun =
                rule.NextRunDateTime ??
                DateTime.Now;

            while (nextRun <= DateTime.Now)
            {
                nextRun = rule.FrequencyCode switch
                {
                    "Hourly" =>
                        nextRun.AddHours(rule.FrequencyInterval),

                    "Daily" =>
                        nextRun.AddDays(rule.FrequencyInterval),

                    "Weekly" =>
                        nextRun.AddDays(7 * rule.FrequencyInterval),

                    "Monthly" =>
                        nextRun.AddMonths(rule.FrequencyInterval),

                    _ =>
                        nextRun.AddDays(1)
                };
            }

            return nextRun;
        }
    }
}
using Automation.Notification.Worker.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Notification.Worker.Workers
{
    public class HeartbeatWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<HeartbeatWorker> _logger;

        public HeartbeatWorker(
            IServiceProvider serviceProvider,
            ILogger<HeartbeatWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "Heartbeat Worker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope =
                        _serviceProvider.CreateScope();

                    var workerLogRepository =
                        scope.ServiceProvider
                             .GetRequiredService<
                                 IWorkerLogRepository>();

                    await workerLogRepository.LogAsync(
                        workerName: nameof(HeartbeatWorker),
                        logLevel: "Information",
                        message:
                            $"Heartbeat received from {Environment.MachineName}");

                    _logger.LogDebug(
                        "Heartbeat recorded.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Heartbeat Worker failure.");

                    try
                    {
                        using var scope =
                            _serviceProvider.CreateScope();

                        var workerLogRepository =
                            scope.ServiceProvider
                                 .GetRequiredService<
                                     IWorkerLogRepository>();

                        await workerLogRepository.LogAsync(
                            workerName: nameof(HeartbeatWorker),
                            logLevel: "Error",
                            message:
                                "Heartbeat worker failure.",
                            exception: ex.ToString());
                    }
                    catch
                    {
                        // Avoid recursive logging failures
                    }
                }

                await Task.Delay(
                    TimeSpan.FromMinutes(1),
                    stoppingToken);
            }

            _logger.LogInformation(
                "Heartbeat Worker stopped.");
        }
    }
}

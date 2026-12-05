using Automation.Schedule.Worker.Helpers;
using Automation.Schedule.Worker.Interfaces;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;
using System.Net.Sockets;

namespace Automation.Schedule.Worker.Workers
{
    public class SchedulerWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SchedulerWorker> _logger;
        private readonly IRabbitMqClient _rabbitMqClient;
        private readonly RabbitMqOptions _rabbitMqOptions;

        public SchedulerWorker(
            IServiceProvider serviceProvider,
            ILogger<SchedulerWorker> logger,
            IRabbitMqClient rabbitMqClient,
            IOptions<RabbitMqOptions> rabbitMqOptions)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _rabbitMqClient = rabbitMqClient;
            _rabbitMqOptions = rabbitMqOptions.Value;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            await LogInformationAsync(
                "SchedulerWorker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessDueSchedulesAsync(
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    await LogErrorAsync(
                        "Unhandled SchedulerWorker exception.",
                        ex);
                }

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(30),
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            await LogInformationAsync(
                "SchedulerWorker stopped.");
        }

        private async Task ProcessDueSchedulesAsync(
    CancellationToken stoppingToken)
        {
            using var scope =
                _serviceProvider.CreateScope();

            var repository =
                scope.ServiceProvider
                    .GetRequiredService<
                        IExecutionScheduleRepository>();

            await LogInformationAsync(
                "Scheduler worker cycle started.");

            var schedules =
                await repository.GetDueSchedulesAsync();

            await LogInformationAsync(
                $"Found {schedules.Count} due schedule(s).");

            foreach (var schedule in schedules)
            {
                if (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                try
                {
                    /*
                     * NextRunDateTime identifies the exact schedule
                     * occurrence being processed.
                     */
                    var scheduledRunDateTime =
                        schedule.NextRunDateTime;

                    await LogInformationAsync(
                        $"Processing " +
                        $"ScheduleId={schedule.ExecutionScheduleId}, " +
                        $"ExecutionTypeId={schedule.ExecutionTypeId}, " +
                        $"EntityId={schedule.EntityId}, " +
                        $"ScheduledRunDateTime={scheduledRunDateTime:O}");

                    /*
                     * Create the root Execution record.
                     *
                     * This must populate:
                     *
                     * Execution.ExecutionScheduleId
                     * Execution.ScheduledDateTime
                     */
                    var executionId =
                        await repository.CreateExecutionAsync(
                            schedule,
                            scheduledRunDateTime);

                    await LogInformationAsync(
                        $"Created ExecutionId={executionId} " +
                        $"from ScheduleId={schedule.ExecutionScheduleId}, " +
                        $"ScheduledRunDateTime={scheduledRunDateTime:O}");

                    /*
                     * Publish the ExecutionId to RabbitMQ.
                     */
                    var messageId =
                        Guid.NewGuid();

                    await RabbitMQPublisher
                        .PublishExecutionQueuedAsync(
                            _rabbitMqClient,
                            _rabbitMqOptions.Exchange,
                            _rabbitMqOptions.ExecutionRoutingKey,
                            new ExecutionQueuedMessage
                            {
                                MessageId =
                                    messageId,

                                ExecutionId =
                                    executionId,

                                CreatedDateTime =
                                    DateTime.UtcNow
                            },
                            stoppingToken);

                    await LogInformationAsync(
                        $"Published ExecutionId={executionId} " +
                        $"to RabbitMQ. MessageId={messageId}");

                    /*
                     * Calculate the next occurrence from the current
                     * scheduled occurrence, not from DateTime.Now.
                     *
                     * This prevents polling delays from shifting an
                     * every-five-minute schedule over time.
                     */
                    var nextRunDateTime =
                        ScheduleCalculator.GetNextRun(
                            schedule,
                            scheduledRunDateTime);

                    /*
                     * If the next occurrence is after the configured
                     * end date, this schedule is complete.
                     */
                    if (
                        nextRunDateTime.HasValue &&
                        schedule.EndDateTime.HasValue &&
                        nextRunDateTime.Value >
                        schedule.EndDateTime.Value
                    )
                    {
                        nextRunDateTime = null;
                    }

                    var remainsActive =
                        nextRunDateTime.HasValue;

                    /*
                     * LastRunDateTime is the occurrence that was just
                     * queued.
                     */
                    await repository.UpdateNextRunAsync(
                        schedule.ExecutionScheduleId,
                        scheduledRunDateTime,
                        nextRunDateTime,
                        remainsActive);

                    await LogInformationAsync(
                        $"Completed " +
                        $"ScheduleId={schedule.ExecutionScheduleId}, " +
                        $"ExecutionId={executionId}, " +
                        $"LastRunDateTime={scheduledRunDateTime:O}, " +
                        $"NextRunDateTime=" +
                        $"{nextRunDateTime?.ToString("O") ?? "NULL"}, " +
                        $"Active={remainsActive}");
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    await LogErrorAsync(
                        $"Failed processing " +
                        $"ScheduleId={schedule.ExecutionScheduleId}",
                        ex);
                }
            }

            await LogInformationAsync(
                "Scheduler worker cycle completed.");
        }

        private async Task LogInformationAsync(
            string message)
        {
            _logger.LogInformation(
                "{Message}",
                message);

            try
            {
                using var scope =
                    _serviceProvider.CreateScope();

                var workerLogRepository =
                    scope.ServiceProvider
                        .GetRequiredService<IWorkerLogRepository>();

                await workerLogRepository.LogAsync(
                    "SchedulerWorker",
                    "Information",
                    message);
            }
            catch (Exception ex)
            {
                /*
                 * Database logging must not stop the worker.
                 * The standard ILogger still records the failure.
                 */
                _logger.LogWarning(
                    ex,
                    "Unable to write SchedulerWorker information log to the database.");
            }
        }

        private async Task LogErrorAsync(
            string message,
            Exception ex)
        {
            _logger.LogError(
                ex,
                "{Message}",
                message);

            try
            {
                using var scope =
                    _serviceProvider.CreateScope();

                var workerLogRepository =
                    scope.ServiceProvider
                        .GetRequiredService<IWorkerLogRepository>();

                await workerLogRepository.LogAsync(
                    "SchedulerWorker",
                    "Error",
                    message,
                    ex.ToString());
            }
            catch (Exception loggingException)
            {
                /*
                 * Preserve the original worker error while also
                 * recording that database logging failed.
                 */
                _logger.LogWarning(
                    loggingException,
                    "Unable to write SchedulerWorker error log to the database.");
            }
        }
    }
}
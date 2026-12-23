using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Options;

namespace Automation.Notification.Worker.Workers
{
    public sealed class WorkflowReportWorker : BackgroundService
    {
        private const string WorkerName = "WorkflowReportWorker";

        private readonly IServiceProvider _serviceProvider;

        private readonly ILogger<WorkflowReportWorker> _logger;

        private readonly IRabbitMqClient _rabbitMqClient;

        private readonly RabbitMqOptions _rabbitMqOptions;

        private const int ReportLeaseSeconds = 120;

        private static readonly TimeSpan LeaseRenewalInterval =
            TimeSpan.FromSeconds(30);

        public WorkflowReportWorker(
            IServiceProvider serviceProvider,
            ILogger<WorkflowReportWorker> logger,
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
            var exchange =
                _rabbitMqOptions.Exchange;

            /*
             * New configuration property.
             * Add WorkflowReportRoutingKey to RabbitMqOptions.
             */
            var routingKey =
                _rabbitMqOptions.WorkflowReportRoutingKey;

            var prefetchCount =
                _rabbitMqOptions.ConsumerPrefetchCount;

            _logger.LogInformation(
                "{WorkerName} started. " +
                "Exchange={Exchange}, " +
                "RoutingKey={RoutingKey}, " +
                "PrefetchCount={PrefetchCount}",
                WorkerName,
                exchange,
                routingKey,
                prefetchCount);

            try
            {
                await RabbitMQConsumer
                    .StartConsumerAsync<WorkflowReportRequestedMessage>(
                        client:
                            _rabbitMqClient,

                        exchange:
                            exchange,

                        routingKey:
                            routingKey,

                        prefetchCount:
                            prefetchCount,

                        onMessageAsync:
                            async (message, cancellationToken) =>
                            {
                                await ProcessMessageAsync(
                                    message,
                                    cancellationToken);
                            },

                        ct:
                            stoppingToken);

                /*
                 * StartConsumerAsync registers a push consumer.
                 * Keep BackgroundService alive.
                 */
                await Task.Delay(
                    Timeout.Infinite,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown.
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "{WorkerName} RabbitMQ consumer failed.",
                    WorkerName);

                throw;
            }
            finally
            {
                _logger.LogInformation(
                    "{WorkerName} stopped.",
                    WorkerName);
            }
        }

        private async Task ProcessMessageAsync(
            WorkflowReportRequestedMessage message,
            CancellationToken cancellationToken)
        {
            if (message == null)
            {
                throw new InvalidOperationException(
                    "Workflow report message is required.");
            }

            /*
             * ***** NEW:
             * Log the deserialized RabbitMQ message identifiers
             * before validating them.
             */
            _logger.LogInformation(
                "Workflow report message received. " +
                "MessageId={MessageId}, " +
                "WorkflowReportQueueId={WorkflowReportQueueId}, " +
                "ExecutionId={ExecutionId}",
                message.MessageId,
                message.WorkflowReportQueueId,
                message.ExecutionId);

            if (message.WorkflowReportQueueId <= 0 ||
                message.ExecutionId <= 0)
            {
                throw new InvalidOperationException(
                    $"Workflow report message contains invalid identifiers. " +
                    $"MessageId={message.MessageId}, " +
                    $"WorkflowReportQueueId={message.WorkflowReportQueueId}, " +
                    $"ExecutionId={message.ExecutionId}");
            }

            using var scope =
                _serviceProvider.CreateScope();

            var repository =
                scope.ServiceProvider
                    .GetRequiredService<IWorkflowReportRepository>();

            var reportService =
                scope.ServiceProvider
                    .GetRequiredService<IWorkflowReportService>();

            var report =
                await repository.ClaimAsync(
                    message.WorkflowReportQueueId,
                    leaseSeconds: ReportLeaseSeconds,
                    maxAttempts: 5,
                    cancellationToken: cancellationToken);

            if (report == null)
            {
                _logger.LogInformation(
                    "Workflow report request is not claimable. " +
                    "WorkflowReportQueueId={QueueId}",
                    message.WorkflowReportQueueId);

                return;
            }

            using var processingCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            /*
             * Start lease renewal in parallel with
             * report generation.
             */
            var renewalTask =
                RenewLeaseLoopAsync(
                    repository,
                    report.WorkflowReportQueueId,
                    report.LeaseToken,
                    processingCts);

            try
            {
                if (report.ExecutionId != message.ExecutionId)
                {
                    throw new InvalidOperationException(
                        "Workflow report message ExecutionId mismatch.");
                }

                var result =
                    await reportService.GenerateAndQueueAsync(
                        report,
                        processingCts.Token);

                await repository.MarkCompletedAsync(
                    report.WorkflowReportQueueId,
                    report.LeaseToken,
                    result.EmailNotificationQueueId,
                    processingCts.Token);

                _logger.LogInformation(
                    "Workflow report email queued successfully. " +
                    "WorkflowReportQueueId={QueueId}, " +
                    "ExecutionId={ExecutionId}, " +
                    "EmailNotificationQueueId={EmailQueueId}",
                    report.WorkflowReportQueueId,
                    report.ExecutionId,
                    result.EmailNotificationQueueId);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Workflow report processing failed. " +
                    "WorkflowReportQueueId={QueueId}",
                    report.WorkflowReportQueueId);

                try
                {
                    await repository.MarkRetryAsync(
                        report.WorkflowReportQueueId,
                        report.LeaseToken,
                        ex.ToString(),
                        maxAttempts: 5,
                        cancellationToken: cancellationToken);
                }
                catch (Exception retryException)
                {
                    _logger.LogWarning(
                        retryException,
                        "Unable to update workflow report retry state. " +
                        "WorkflowReportQueueId={QueueId}",
                        report.WorkflowReportQueueId);
                }

                throw;
            }
            finally
            {
                processingCts.Cancel();

                try
                {
                    await renewalTask;
                }
                catch (OperationCanceledException)
                    when (processingCts.IsCancellationRequested)
                {
                    // Expected during shutdown of renewal loop.
                }
            }
        }

        private async Task RenewLeaseLoopAsync(
    IWorkflowReportRepository repository,
    int workflowReportQueueId,
    Guid leaseToken,
    CancellationTokenSource processingCts)
        {
            try
            {
                while (!processingCts.IsCancellationRequested)
                {
                    await Task.Delay(
                        LeaseRenewalInterval,
                        processingCts.Token);

                    await repository.RenewLeaseAsync(
                        workflowReportQueueId,
                        leaseToken,
                        leaseSeconds: ReportLeaseSeconds,
                        cancellationToken: processingCts.Token);

                    _logger.LogDebug(
                        "Workflow report lease renewed. " +
                        "WorkflowReportQueueId={QueueId}",
                        workflowReportQueueId);
                }
            }
            catch (OperationCanceledException)
                when (processingCts.IsCancellationRequested)
            {
                // Normal shutdown.
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Workflow report lease renewal failed. " +
                    "WorkflowReportQueueId={QueueId}",
                    workflowReportQueueId);

                /*
                 * Stop report generation if lease ownership
                 * can no longer be maintained.
                 */
                processingCts.Cancel();

                throw;
            }
        }
    }
}
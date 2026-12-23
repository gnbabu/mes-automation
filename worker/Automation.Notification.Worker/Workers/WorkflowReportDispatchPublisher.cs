using Automation.Notification.Worker.Interfaces;
using Automation.Notification.Worker.Models;
using Microsoft.Extensions.Options;
using Shared.Data.Interfaces;
using Shared.Options;
using System.Text.Json;
using RabbitMQ.Client;
using System.Text;

namespace Automation.Notification.Worker.Workers
{
    public sealed class WorkflowReportDispatchPublisher
        : BackgroundService
    {
        private const int BatchSize = 25;

        private static readonly TimeSpan PollInterval =
            TimeSpan.FromSeconds(15);

        private static readonly TimeSpan ErrorBackoff =
            TimeSpan.FromSeconds(15);

        private readonly IServiceProvider _serviceProvider;

        private readonly ILogger<WorkflowReportDispatchPublisher>
            _logger;

        private readonly IRabbitMqClient _rabbitMqClient;

        private readonly RabbitMqOptions _rabbitMqOptions;

        public WorkflowReportDispatchPublisher(
            IServiceProvider serviceProvider,
            ILogger<WorkflowReportDispatchPublisher> logger,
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
            _logger.LogInformation(
                "WorkflowReportDispatchPublisher started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PublishPendingAsync(stoppingToken);

                    await Task.Delay(
                        PollInterval,
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Workflow report dispatch publishing failed.");

                    try
                    {
                        await Task.Delay(
                            ErrorBackoff,
                            stoppingToken);
                    }
                    catch (OperationCanceledException)
                        when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                }
            }

            _logger.LogInformation(
                "WorkflowReportDispatchPublisher stopped.");
        }

        private async Task PublishPendingAsync(
            CancellationToken cancellationToken)
        {
            using var scope =
                _serviceProvider.CreateScope();

            var repository =
                scope.ServiceProvider
                    .GetRequiredService<IWorkflowReportRepository>();

            var candidates =
                await repository.GetPendingForPublishAsync(
                    BatchSize,
                    cancellationToken);

            foreach (var candidate in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await PublishAsync(
                    candidate,
                    cancellationToken);
            }
        }

        private async Task PublishAsync(
            WorkflowReportPublishCandidate candidate,
            CancellationToken cancellationToken)
        {
            var message =
                new WorkflowReportRequestedMessage
                {
                    MessageId = Guid.NewGuid(),

                    WorkflowReportQueueId =
                        candidate.WorkflowReportQueueId,

                    ExecutionId =
                        candidate.ExecutionId,

                    CreatedDateTime =
                        DateTime.UtcNow
                };

            /*
                Create a publisher-confirm-enabled channel.
            */
            await using var channel =
                await _rabbitMqClient.CreateChannelAsync(
                    enablesPublisherConfirms: true,
                    ct: cancellationToken);

            /*
                Ensure the exchange exists.
            */
            await _rabbitMqClient.DeclareExchangeAsync(
                channel,
                _rabbitMqOptions.Exchange,
                ExchangeType.Topic,
                durable: true,
                ct: cancellationToken);

            var body =
                Encoding.UTF8.GetBytes(
                    JsonSerializer.Serialize(message));

            var properties =
                new BasicProperties
                {
                    Persistent = true,

                    MessageId =
                        message.MessageId.ToString(),

                    ContentType =
                        "application/json"
                };

            /*
                Publish with broker confirmation.
            */
            await _rabbitMqClient.PublishWithConfirmAsync(
                channel,
                _rabbitMqOptions.Exchange,
                _rabbitMqOptions.WorkflowReportRoutingKey,
                body,
                properties,
                mandatory: true,
                ct: cancellationToken);

            _logger.LogInformation(
                "Workflow report message published. " +
                "WorkflowReportQueueId={QueueId}, " +
                "ExecutionId={ExecutionId}, " +
                "MessageId={MessageId}",
                candidate.WorkflowReportQueueId,
                candidate.ExecutionId,
                message.MessageId);
        }
    }
}
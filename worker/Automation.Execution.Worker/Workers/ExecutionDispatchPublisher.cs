using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;

namespace Automation.Execution.Worker.Workers
{
    public class ExecutionDispatchPublisher : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;

        private readonly ILogger<ExecutionDispatchPublisher> _logger;

        private readonly IRabbitMqClient _rabbitMqClient;

        private readonly RabbitMqOptions _rabbitMqOptions;

        private const int BatchSize = 1;

        private const int LeaseSeconds = 120;

        private static readonly TimeSpan PollInterval =
            TimeSpan.FromSeconds(5);

        private static readonly TimeSpan ErrorBackoff =
            TimeSpan.FromSeconds(15);

        public ExecutionDispatchPublisher(
            IServiceProvider serviceProvider,
            ILogger<ExecutionDispatchPublisher> logger,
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
                "ExecutionDispatchPublisher started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessPendingDispatchesAsync(
                        stoppingToken);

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
                        "Execution dispatch publishing failed.");

                    // ***** UPDATED: Apply backoff after failure.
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
                "ExecutionDispatchPublisher stopped.");
        }

        private async Task ProcessPendingDispatchesAsync(
            CancellationToken cancellationToken)
        {
            using var scope =
                _serviceProvider.CreateScope();

            var repository =
                scope.ServiceProvider
                    .GetRequiredService<IExecutionRepository>();

            /*
             * Claim one dispatch at a time.
             *
             * SQL assigns:
             * - LeaseToken
             * - LeaseExpiresDateTime
             * - AttemptCount
             */
            var dispatches =
                await repository.ClaimPendingDispatchesAsync(
                    BatchSize,
                    LeaseSeconds);

            foreach (var dispatch in dispatches)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await PublishDispatchAsync(
                    repository,
                    dispatch,
                    cancellationToken);
            }
        }

        private async Task PublishDispatchAsync(
            IExecutionRepository repository,
            ExecutionDispatchModel dispatch,
            CancellationToken cancellationToken)
        {
            var messageId = Guid.NewGuid();

            /*
             * STEP 1:
             * Publish the RabbitMQ message.
             */
            try
            {
                await RabbitMQPublisher
                    .PublishExecutionQueuedAsync(
                        _rabbitMqClient,
                        _rabbitMqOptions.Exchange,
                        _rabbitMqOptions.ExecutionRoutingKey,
                        new ExecutionQueuedMessage
                        {
                            MessageId = messageId,
                            ExecutionId = dispatch.ExecutionId,
                            CreatedDateTime = DateTime.UtcNow
                        },
                        cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                /*
                 * ***** UPDATED:
                 * Preserve lease during shutdown.
                 *
                 * SQL will recover the dispatch after
                 * LeaseExpiresDateTime.
                 */
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "RabbitMQ publication failed. " +
                    "ExecutionDispatchId={DispatchId}, " +
                    "ExecutionId={ExecutionId}",
                    dispatch.ExecutionDispatchId,
                    dispatch.ExecutionId);

                /*
                 * ***** UPDATED:
                 * Release only when publication failed.
                 *
                 * This assumes the publisher can distinguish
                 * a confirmed rejection from an uncertain
                 * delivery outcome.
                 */
                try
                {
                    await repository.ReleaseDispatchAsync(
                        dispatch.ExecutionDispatchId,
                        dispatch.LeaseToken,
                        ex.ToString());
                }
                catch (Exception releaseException)
                {
                    _logger.LogWarning(
                        releaseException,
                        "Unable to release dispatch lease. " +
                        "ExecutionDispatchId={DispatchId}",
                        dispatch.ExecutionDispatchId);
                }

                throw;
            }

            /*
             * STEP 2:
             * Persist successful publication.
             *
             * ***** UPDATED:
             * Keep this separate from RabbitMQ publishing.
             */
            try
            {
                await repository.MarkDispatchPublishedAsync(
                    dispatch.ExecutionDispatchId,
                    dispatch.LeaseToken);

                _logger.LogInformation(
                    "Execution dispatch published. " +
                    "ExecutionDispatchId={DispatchId}, " +
                    "ExecutionId={ExecutionId}, " +
                    "MessageId={MessageId}, " +
                    "Attempt={Attempt}",
                    dispatch.ExecutionDispatchId,
                    dispatch.ExecutionId,
                    messageId,
                    dispatch.AttemptCount);
            }
            catch (Exception ex)
            {
                /*
                 * ***** UPDATED:
                 * RabbitMQ may already have accepted
                 * the message.
                 *
                 * Do not release the dispatch to Pending.
                 *
                 * Leave the current Publishing lease
                 * untouched so SQL can recover it after
                 * lease expiration.
                 */
                _logger.LogError(
                    ex,
                    "RabbitMQ publication succeeded but " +
                    "dispatch status persistence failed. " +
                    "ExecutionDispatchId={DispatchId}, " +
                    "ExecutionId={ExecutionId}, " +
                    "LeaseToken={LeaseToken}",
                    dispatch.ExecutionDispatchId,
                    dispatch.ExecutionId,
                    dispatch.LeaseToken);

                throw;
            }
        }
    }
}
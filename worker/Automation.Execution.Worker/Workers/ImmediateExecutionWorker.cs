using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Automation.Execution.Worker.TestRunner;
using Microsoft.Extensions.Options;
using Shared.Common;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using Shared.Options;

namespace Automation.Execution.Worker.Workers
{
    public class ImmediateExecutionWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;

        private readonly ILogger<ImmediateExecutionWorker> _logger;

        private readonly IRabbitMqClient _rabbitMqClient;

        private readonly RabbitMqOptions _rabbitMqOptions;

        private readonly ExecutionRunScheduler _scheduler;

        private readonly SemaphoreSlim _concurrencyLimiter;

        public ImmediateExecutionWorker(
            IServiceProvider serviceProvider,
            ILogger<ImmediateExecutionWorker> logger,
            IConfiguration configuration,
            IRabbitMqClient rabbitMqClient,
            IOptions<RabbitMqOptions> rabbitMqOptions)
        {
            _serviceProvider =
                serviceProvider;

            _logger =
                logger;

            _rabbitMqClient =
                rabbitMqClient;

            _rabbitMqOptions =
                rabbitMqOptions.Value;

            var maxParallelRuns =
                configuration.GetValue<int>(
                    "TestExecution:MaxParallelRuns",
                    1);

            _scheduler =
                new ExecutionRunScheduler(
                    maxParallelRuns);

            _concurrencyLimiter =
                new SemaphoreSlim(
                    maxParallelRuns,
                    maxParallelRuns);
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            var exchange =
                _rabbitMqOptions.Exchange;

            var routingKey =
                _rabbitMqOptions.ExecutionRoutingKey;

            var prefetchCount =
                _rabbitMqOptions.ConsumerPrefetchCount;

            _logger.LogInformation(
                "ImmediateExecutionWorker started. " +
                "Exchange={Exchange}, " +
                "RoutingKey={RoutingKey}, " +
                "PrefetchCount={PrefetchCount}, " +
                "MaxParallelRuns={MaxParallelRuns}",
                exchange,
                routingKey,
                prefetchCount,
                _scheduler.MaxParallelRuns);

            await LogInformationAsync(
                $"ImmediateExecutionWorker started. " +
                $"Exchange={exchange}, " +
                $"RoutingKey={routingKey}, " +
                $"PrefetchCount={prefetchCount}, " +
                $"MaxParallelRuns={_scheduler.MaxParallelRuns}");

            try
            {
                /*
                 * RabbitMQConsumer should:
                 *
                 * 1. Bind a queue to exchange/routing key.
                 * 2. Deserialize ExecutionQueuedMessage.
                 * 3. Invoke the callback.
                 * 4. ACK only when the callback succeeds.
                 * 5. NACK/requeue when the callback throws.
                 */
                await RabbitMQConsumer
                    .StartConsumerAsync<ExecutionQueuedMessage>(
                        client:
                            _rabbitMqClient,

                        exchange:
                            exchange,

                        routingKey:
                            routingKey,

                        prefetchCount:
                            prefetchCount,

                        onMessageAsync:
                            async (
                                message,
                                cancellationToken) =>
                            {
                                await ProcessMessageAsync(
                                    message,
                                    cancellationToken);
                            },

                        ct:
                            stoppingToken);

                /*
                 * StartExecutionConsumerAsync registers the
                 * push consumer. Keep the BackgroundService alive.
                 */
                await Task.Delay(
                    Timeout.Infinite,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                /*
                 * Normal worker shutdown.
                 */
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "ImmediateExecutionWorker RabbitMQ consumer failed.");

                await LogErrorAsync(
                    "ImmediateExecutionWorker RabbitMQ consumer failed.",
                    ex);

                throw;
            }
            finally
            {
                _logger.LogInformation(
                    "ImmediateExecutionWorker stopped.");

                await LogInformationAsync(
                    "ImmediateExecutionWorker stopped.");
            }
        }

        private async Task ProcessMessageAsync(
            ExecutionQueuedMessage message,
            CancellationToken cancellationToken)
        {
            if (message == null)
            {
                throw new InvalidOperationException(
                    "RabbitMQ execution message is required.");
            }

            if (message.ExecutionId <= 0)
            {
                throw new InvalidOperationException(
                    $"RabbitMQ message contains an invalid " +
                    $"ExecutionId. MessageId={message.MessageId}");
            }

            var acquired =
                false;

            await _concurrencyLimiter.WaitAsync(
                cancellationToken);

            acquired = true;

            try
            {
                using var logScope =
                    _logger.BeginScope(
                        new Dictionary<string, object>
                        {
                            ["MessageId"] =
                                message.MessageId,

                            ["ExecutionId"] =
                                message.ExecutionId
                        });

                await LogInformationAsync(
                    $"RabbitMQ execution message received. " +
                    $"MessageId={message.MessageId}, " +
                    $"ExecutionId={message.ExecutionId}");

                using var scope =
                    _serviceProvider.CreateScope();

                var executionRepository =
                    scope.ServiceProvider
                        .GetRequiredService<
                            IExecutionRepository>();

                var execution =
                    await executionRepository
                        .GetByIdAsync(
                            message.ExecutionId);

                /*
                 * The Execution record should exist before
                 * the message is published.
                 *
                 * Throw so RabbitMQ can requeue the message
                 * if this is a temporary database consistency
                 * or availability problem.
                 */
                if (execution == null)
                {
                    throw new InvalidOperationException(
                        $"ExecutionId={message.ExecutionId} " +
                        "was not found.");
                }

                /*
                 * RabbitMQ provides at-least-once delivery.
                 *
                 * A previously processed message may therefore
                 * be delivered again. Completed, failed, or
                 * in-progress execution records must not run twice.
                 */
                if (
                    !string.Equals(
                        execution.ExecutionStatusName,
                        "Queued",
                        StringComparison.OrdinalIgnoreCase)
                )
                {
                    await LogInformationAsync(
                        $"Duplicate or stale message ignored. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"Status={execution.ExecutionStatusName}, " +
                        $"MessageId={message.MessageId}");

                    /*
                     * Return successfully so the consumer ACKs
                     * the duplicate message.
                     */
                    return;
                }

                /*
                 * Local scheduler protection prevents duplicate
                 * execution within this worker instance.
                 */
                if (
                    _scheduler.IsRunning(
                        execution.ExecutionId)
                )
                {
                    await LogInformationAsync(
                        $"Execution is already running in this " +
                        $"worker instance. " +
                        $"ExecutionId={execution.ExecutionId}");

                    return;
                }

                if (
                    !_scheduler.TryReserve(
                        execution)
                )
                {
                    throw new InvalidOperationException(
                        $"ExecutionId={execution.ExecutionId} " +
                        "could not reserve an execution slot.");
                }

                try
                {
                    await ProcessExecutionAsync(
                        execution,
                        cancellationToken);
                }
                finally
                {
                    _scheduler.Release(
                        execution.ExecutionId);
                }

                await LogInformationAsync(
                    $"RabbitMQ execution message completed. " +
                    $"MessageId={message.MessageId}, " +
                    $"ExecutionId={message.ExecutionId}");
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                await LogInformationAsync(
                    $"Execution processing cancelled. " +
                    $"MessageId={message.MessageId}, " +
                    $"ExecutionId={message.ExecutionId}");

                /*
                 * Rethrow so the consumer does not ACK a
                 * message interrupted during shutdown.
                 */
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "RabbitMQ execution processing failed. " +
                    "MessageId={MessageId}, " +
                    "ExecutionId={ExecutionId}",
                    message.MessageId,
                    message.ExecutionId);

                await LogErrorAsync(
                    $"RabbitMQ execution processing failed. " +
                    $"MessageId={message.MessageId}, " +
                    $"ExecutionId={message.ExecutionId}",
                    ex);

                /*
                 * Rethrow so RabbitMQConsumer can perform its
                 * configured NACK/requeue or dead-letter behavior.
                 */
                throw;
            }
            finally
            {
                if (acquired)
                {
                    _concurrencyLimiter.Release();
                }
            }
        }

        private async Task ProcessExecutionAsync(
            Automation.Execution.Worker.Models.Execution execution,
            CancellationToken cancellationToken)
        {
            using var scope =
                _serviceProvider.CreateScope();

            var executionRepository =
                scope.ServiceProvider
                    .GetRequiredService<
                        IExecutionRepository>();

            try
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                /*
                 * The database claim must atomically update:
                 *
                 * Queued → In Progress
                 *
                 * and return false if another consumer already
                 * claimed the execution.
                 */
                var claimed =
                    await executionRepository
                        .TryMarkInProgressAsync(
                            execution.ExecutionId);

                if (!claimed)
                {
                    await LogInformationAsync(
                        $"Execution could not be claimed. " +
                        $"ExecutionId={execution.ExecutionId}");

                    return;
                }

                await LogInformationAsync(
                    $"Execution started. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"Type={execution.ExecutionTypeId}, " +
                    $"EntityId={execution.EntityId}");

                switch (
                    (ExecutionType)
                    execution.ExecutionTypeId)
                {
                    case ExecutionType.Release:

                        await ProcessReleaseAsync(
                            execution,
                            executionRepository,
                            cancellationToken);

                        break;

                    case ExecutionType.TestSuite:

                        await ProcessTestSuiteAsync(
                            execution,
                            executionRepository,
                            cancellationToken);

                        break;

                    case ExecutionType.TestCase:

                        await ProcessTestCaseAsync(
                            execution,
                            cancellationToken);

                        await executionRepository
                            .MarkCompletedAsync(
                                execution.ExecutionId);

                        await LogInformationAsync(
                            $"Test Case execution completed. " +
                            $"ExecutionId={execution.ExecutionId}");

                        break;

                    default:

                        throw new InvalidOperationException(
                            $"Unsupported ExecutionTypeId " +
                            $"{execution.ExecutionTypeId}.");
                }

                /*
                 * Evaluate only after this execution has been
                 * processed. This allows Test Case completion
                 * to roll up to Test Suite and Release parents.
                 *
                 * The current repository method evaluates all
                 * eligible parents. We can later narrow this to
                 * a ParentExecutionId-specific method.
                 */
                await executionRepository
                    .EvaluateParentExecutionsAsync();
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
                    "Execution failed. " +
                    "ExecutionId={ExecutionId}",
                    execution.ExecutionId);

                await executionRepository
                    .MarkFailedAsync(
                        execution.ExecutionId);

                await executionRepository
                    .EvaluateParentExecutionsAsync();

                await LogErrorAsync(
                    $"Execution failed. " +
                    $"ExecutionId={execution.ExecutionId}",
                    ex);

                throw;
            }
        }

        private async Task ProcessReleaseAsync(
            Automation.Execution.Worker.Models.Execution execution,
            IExecutionRepository executionRepository,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Processing Release Execution. " +
                "ExecutionId={ExecutionId}, " +
                "ReleaseId={EntityId}, " +
                "IsExpanded={IsExpanded}",
                execution.ExecutionId,
                execution.EntityId,
                execution.IsExpanded);

            if (execution.IsExpanded)
            {
                await LogInformationAsync(
                    $"Release execution was already expanded. " +
                    $"ExecutionId={execution.ExecutionId}");

                return;
            }

            await LogInformationAsync(
                $"Creating child Test Suite executions " +
                $"for ReleaseId={execution.EntityId}");

            /*
             * This method now returns the created child
             * ExecutionIds rather than only a count.
             */
            var childExecutionIds =
                await executionRepository
                    .CreateReleaseChildrenAsync(
                        execution.ExecutionId);

            await executionRepository
                .MarkExpandedAsync(
                    execution.ExecutionId);

            if (childExecutionIds.Count == 0)
            {
                await LogInformationAsync(
                    $"ReleaseId={execution.EntityId} contains " +
                    "no active Test Suites. Marking execution complete.");

                await executionRepository
                    .MarkCompletedAsync(
                        execution.ExecutionId);

                return;
            }

            await PublishChildExecutionsAsync(
                execution.ExecutionId,
                childExecutionIds,
                cancellationToken);

            await LogInformationAsync(
                $"Created and published " +
                $"{childExecutionIds.Count} Test Suite " +
                $"execution(s) for ReleaseId={execution.EntityId}.");
        }

        private async Task ProcessTestSuiteAsync(
            Automation.Execution.Worker.Models.Execution execution,
            IExecutionRepository executionRepository,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Processing Test Suite Execution. " +
                "ExecutionId={ExecutionId}, " +
                "TestSuiteId={EntityId}, " +
                "IsExpanded={IsExpanded}",
                execution.ExecutionId,
                execution.EntityId,
                execution.IsExpanded);

            if (execution.IsExpanded)
            {
                await LogInformationAsync(
                    $"Test Suite execution was already expanded. " +
                    $"ExecutionId={execution.ExecutionId}");

                return;
            }

            await LogInformationAsync(
                $"Creating child Test Case executions " +
                $"for TestSuiteId={execution.EntityId}");

            /*
             * This method now returns the created child
             * ExecutionIds rather than only a count.
             */
            var childExecutionIds =
                await executionRepository
                    .CreateTestSuiteChildrenAsync(
                        execution.ExecutionId);

            await executionRepository
                .MarkExpandedAsync(
                    execution.ExecutionId);

            if (childExecutionIds.Count == 0)
            {
                await LogInformationAsync(
                    $"TestSuiteId={execution.EntityId} contains " +
                    "no active Test Cases. Marking execution complete.");

                await executionRepository
                    .MarkCompletedAsync(
                        execution.ExecutionId);

                return;
            }

            await PublishChildExecutionsAsync(
                execution.ExecutionId,
                childExecutionIds,
                cancellationToken);

            await LogInformationAsync(
                $"Created and published " +
                $"{childExecutionIds.Count} Test Case " +
                $"execution(s) for TestSuiteId={execution.EntityId}.");
        }

        private async Task PublishChildExecutionsAsync(
            int parentExecutionId,
            IReadOnlyList<int> childExecutionIds,
            CancellationToken cancellationToken)
        {
            foreach (
                var childExecutionId in childExecutionIds)
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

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
                                childExecutionId,

                            CreatedDateTime =
                                DateTime.UtcNow
                        },
                        cancellationToken);

                await LogInformationAsync(
                    $"Published child execution to RabbitMQ. " +
                    $"ParentExecutionId={parentExecutionId}, " +
                    $"ExecutionId={childExecutionId}, " +
                    $"MessageId={messageId}");
            }
        }

        private async Task ProcessTestCaseAsync(
            Automation.Execution.Worker.Models.Execution execution,
            CancellationToken cancellationToken)
        {
            using var scope =
                _serviceProvider.CreateScope();

            var executionRepository =
                scope.ServiceProvider
                    .GetRequiredService<IExecutionRepository>();

            var runner =
                scope.ServiceProvider
                    .GetRequiredService<ITestRunner>();

            var tokenGenerator =
                scope.ServiceProvider
                    .GetRequiredService<ServiceTokenGenerator>();

            cancellationToken.ThrowIfCancellationRequested();

            TestCaseExecutionData testCaseData;

            try
            {
                await LogInformationAsync(
                    $"Loading Test Case execution metadata. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"TestCaseAssignmentId={execution.EntityId}");

                /*
                 * Test Case Execution.EntityId contains
                 * TestCaseAssignmentId, not TestCaseId.
                 */
                testCaseData =
                    await executionRepository
                        .GetTestCaseExecutionDataAsync(
                            execution.EntityId);

                await LogInformationAsync(
                    $"Execution metadata loaded. " +
                    $"TestCaseId={testCaseData.TestCaseId}, " +
                    $"TestSuiteId={testCaseData.TestSuiteId}");
            }
            catch (Exception ex)
            {
                await LogErrorAsync(
                    $"Failed to load Test Case metadata. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"TestCaseAssignmentId={execution.EntityId}",
                    ex);

                throw;
            }

            if (
                string.IsNullOrWhiteSpace(
                    testCaseData.ActiveLocationPath)
            )
            {
                throw new InvalidOperationException(
                    $"TestSuiteId={testCaseData.TestSuiteId} " +
                    "does not have an ActiveLocationPath.");
            }

            if (
                string.IsNullOrWhiteSpace(
                    testCaseData.EntryAssembly)
            )
            {
                throw new InvalidOperationException(
                    $"TestSuiteId={testCaseData.TestSuiteId} " +
                    "does not have an EntryAssembly.");
            }

            if (
                string.IsNullOrWhiteSpace(
                    testCaseData.EntryClass)
            )
            {
                throw new InvalidOperationException(
                    $"TestCaseId={testCaseData.TestCaseId} " +
                    "does not have an EntryClass.");
            }

            if (
                string.IsNullOrWhiteSpace(
                    testCaseData.EntryMethod)
            )
            {
                throw new InvalidOperationException(
                    $"TestCaseId={testCaseData.TestCaseId} " +
                    "does not have an EntryMethod.");
            }

            if (
                string.IsNullOrWhiteSpace(
                    testCaseData.EntryMethod)
            )
            {
                throw new InvalidOperationException(
                    $"TestCaseId={testCaseData.TestCaseId} " +
                    "does not have an EntryMethod.");
            }

            await LogInformationAsync(
                $"Executing Test Case. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"TestCaseAssignmentId={execution.EntityId}, " +
                $"TestCaseId={testCaseData.TestCaseId}, " +
                $"EntryAssembly={testCaseData.EntryAssembly}, " +
                $"EntryClass={testCaseData.EntryClass}, " +
                $"EntryMethod={testCaseData.EntryMethod}, " +
                $"ActiveLocationPath=" +
                $"{testCaseData.ActiveLocationPath}");

            IReadOnlyList<TestExecutionResult> results;

            try
            {
                results =
                    await runner.RunAsync(
                        new TestRunRequest
                        {
                            LibsPath =
                                testCaseData.ActiveLocationPath,

                            Library =
                                testCaseData.EntryAssembly,

                            ClassName =
                                testCaseData.EntryClass,

                            MethodName =
                                testCaseData.EntryMethod,

                            Browser =
                                execution.Browser,

                            EnvironmentId =
                                execution.EnvironmentId,

                            ExecutionId =
                                execution.ExecutionId,

                            TestCaseAssignmentId =
                                execution.EntityId,

                            UseLoginAliases = true,

                            AccessToken =
                                tokenGenerator
                                    .GenerateTestRunnerToken()
                        });
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                await LogInformationAsync(
                    $"Test Case execution cancelled. " +
                    $"ExecutionId={execution.ExecutionId}");

                throw;
            }
            catch (Exception ex)
            {
                await LogErrorAsync(
                    $"TestRunner failed. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"TestCaseId={testCaseData.TestCaseId}, " +
                    $"EntryMethod={testCaseData.EntryMethod}",
                    ex);

                throw;
            }

            if (
                results == null ||
                results.Count == 0
            )
            {
                throw new InvalidOperationException(
                    $"TestRunner returned no results. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"TestCaseId={testCaseData.TestCaseId}, " +
                    $"EntryMethod={testCaseData.EntryMethod}");
            }

            var hasFailure = false;

            foreach (var result in results)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var status =
                    result.Outcome.ToString();

                var durationSeconds =
                    result.DurationSeconds;

                /*
                 * Calculate duration if the runner did not
                 * populate it directly.
                 */
                if (
                    !durationSeconds.HasValue &&
                    result.StartTime.HasValue &&
                    result.EndTime.HasValue
                )
                {
                    durationSeconds =
                        (
                            result.EndTime.Value -
                            result.StartTime.Value
                        ).TotalSeconds;
                }

                var errorMessage =
                    !string.IsNullOrWhiteSpace(
                        result.ErrorMessage)
                        ? result.ErrorMessage
                        : result.Message;

                var executionResult =
                    new TestExecutionResult
                    {
                        QueueId =
                            result.QueueId,

                        Name =
                            result.Name,

                        ClassName =
                            result.ClassName,

                        Outcome =
                            result.Outcome,

                        Status =
                            status,

                        Message =
                            result.Message,

                        ErrorMessage =
                            errorMessage ?? string.Empty,

                        StartTime =
                            result.StartTime,

                        EndTime =
                            result.EndTime,

                        DurationSeconds =
                            durationSeconds,

                        WasIsolated =
                            result.WasIsolated
                    };

                await executionRepository
                    .SaveExecutionResultAsync(
                        execution.ExecutionId,
                        executionResult);

                await LogInformationAsync(
                    $"Execution result saved. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"TestName={result.Name}, " +
                    $"Outcome={result.Outcome}, " +
                    $"DurationSeconds=" +
                    $"{durationSeconds?.ToString("0.##") ?? "NULL"}, " +
                    $"WasIsolated={result.WasIsolated}");

                if (
                    result.Outcome !=
                    TestOutcome.Passed
                )
                {
                    hasFailure = true;
                }
            }

            /*
             * ProcessExecutionAsync marks the execution Failed
             * when this exception is thrown.
             *
             * If every result passed, ProcessExecutionAsync
             * marks the execution Completed.
             */
            if (hasFailure)
            {
                var failedResults =
                    results
                        .Where(
                            result =>
                                result.Outcome !=
                                TestOutcome.Passed)
                        .ToList();

                foreach (var failedResult in failedResults)
                {
                    var failureMessage =
                        !string.IsNullOrWhiteSpace(
                            failedResult.ErrorMessage)
                            ? failedResult.ErrorMessage
                            : failedResult.Message;

                    await LogErrorAsync(
                        $"Test result failed. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"TestName={failedResult.Name}, " +
                        $"ClassName={failedResult.ClassName}, " +
                        $"Outcome={failedResult.Outcome}, " +
                        $"WasIsolated={failedResult.WasIsolated}, " +
                        $"Message={failureMessage}",
                        new InvalidOperationException(
                            failureMessage));
                }

                var failureSummary =
                    string.Join(
                        Environment.NewLine,
                        failedResults.Select(
                            result =>
                            {
                                var message =
                                    !string.IsNullOrWhiteSpace(
                                        result.ErrorMessage)
                                        ? result.ErrorMessage
                                        : result.Message;

                                return
                                    $"{result.Name}: " +
                                    $"{result.Outcome}" +
                                    (
                                        string.IsNullOrWhiteSpace(message)
                                            ? string.Empty
                                            : $" - {message}"
                                    );
                            }));

                throw new InvalidOperationException(
                    $"One or more test results did not pass. " +
                    $"ExecutionId={execution.ExecutionId}." +
                    Environment.NewLine +
                    failureSummary);
            }

            await LogInformationAsync(
                $"All TestRunner results passed. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"ResultCount={results.Count}");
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
                        .GetRequiredService<
                            IWorkerLogRepository>();

                await workerLogRepository.LogAsync(
                    "ImmediateExecutionWorker",
                    "Information",
                    message);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to write ImmediateExecutionWorker " +
                    "information log to the database.");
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
                        .GetRequiredService<
                            IWorkerLogRepository>();

                await workerLogRepository.LogAsync(
                    "ImmediateExecutionWorker",
                    "Error",
                    message,
                    ex.ToString());
            }
            catch (Exception loggingException)
            {
                _logger.LogWarning(
                    loggingException,
                    "Unable to write ImmediateExecutionWorker " +
                    "error log to the database.");
            }
        }
    }
}
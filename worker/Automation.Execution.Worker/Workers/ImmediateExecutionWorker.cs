using Automation.Execution.Worker.Helpers;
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

        private readonly IOptions<TestRuntimeSettings> _runtimeSettings;

        private readonly SemaphoreSlim _concurrencyLimiter;

        public ImmediateExecutionWorker(
            IServiceProvider serviceProvider,
            ILogger<ImmediateExecutionWorker> logger,
            IConfiguration configuration,
            IRabbitMqClient rabbitMqClient,
            IOptions<TestRuntimeSettings> runtimeSettings,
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

            _runtimeSettings = runtimeSettings;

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

            //
            // INITIALIZE RUNTIME DIRECTORIES
            //
            TestRuntimeDirectoryInitializer.Initialize(
                _runtimeSettings,
                _logger);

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
                    .GetRequiredService<IExecutionRepository>();

            bool executionClaimed = false;

            // ***** NEW: Track whether this is a Workflow Release.
            bool isWorkflowRelease = false;

            // ***** NEW: Resolve workflow before claiming execution.
            // If SQL fails here, execution remains Queued.
            // RabbitMQ can retry without losing the execution.
            if (execution.ExecutionTypeId == ExecutionType.Release)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var workflow =
                    await executionRepository.GetReleaseWorkflowAsync(
                        execution.EntityId);

                isWorkflowRelease =
                    workflow?.IsEnabled == true;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                /*
                 * Atomically claim:
                 *
                 * Queued -> InProgress
                 */
                var claimed =
                    await executionRepository.TryMarkInProgressAsync(
                        execution.ExecutionId);

                if (!claimed)
                {
                    await LogInformationAsync(
                        $"Execution could not be claimed. " +
                        $"ExecutionId={execution.ExecutionId}");

                    return;
                }

                executionClaimed = true;

                await LogInformationAsync(
                    $"Execution started. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"Type={execution.ExecutionTypeId}, " +
                    $"EntityId={execution.EntityId}");

                switch ((ExecutionType)execution.ExecutionTypeId)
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
                            execution.EntityId,
                            cancellationToken);

                        await executionRepository.MarkCompletedAsync(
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
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // ***** PRESERVED: Do not overwrite interrupted execution status.
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Execution processing failed. " +
                    "ExecutionId={ExecutionId}, " +
                    "ExecutionTypeId={ExecutionTypeId}",
                    execution.ExecutionId,
                    execution.ExecutionTypeId);

                // ***** NEW: Preserve Workflow Release for reconciliation.
                if (executionClaimed && isWorkflowRelease)
                {
                    await LogErrorAsync(
                        $"Workflow Release initialization failed. " +
                        $"ReleaseExecutionId={execution.ExecutionId}. " +
                        "Execution remains InProgress for recovery.",
                        ex);

                    // ***** NEW: Do not mark Workflow Release Failed.
                    // Reconciliation will resume the InProgress execution.
                    return;
                }

                // ***** PRESERVED: Standard Execution and TestCase failures.
                if (executionClaimed)
                {
                    await executionRepository.MarkFailedAsync(
                        execution.ExecutionId);
                }

                await LogErrorAsync(
                    $"Execution failed. " +
                    $"ExecutionId={execution.ExecutionId}",
                    ex);

                throw;
            }
            finally
            {
                if (
                    executionClaimed &&
                    execution.ExecutionTypeId == ExecutionType.TestCase
                )
                {
                    try
                    {
                        await executionRepository
                            .CompleteTestDataPoolReservationsAsync(
                                execution.ExecutionId);

                        _logger.LogInformation(
                            "Test Data Pool reservations completed. " +
                            "ExecutionId={ExecutionId}",
                            execution.ExecutionId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to complete Test Data Pool reservations. " +
                            "ExecutionId={ExecutionId}",
                            execution.ExecutionId);
                    }
                }
            }
        }

        private async Task ProcessReleaseAsync(
            Automation.Execution.Worker.Models.Execution execution,
            IExecutionRepository executionRepository,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await LogInformationAsync(
                $"Processing Release execution. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"ReleaseId={execution.EntityId}");

            var workflow =
                await executionRepository.GetReleaseWorkflowAsync(
                    execution.EntityId);

            if (workflow?.IsEnabled == true)
            {
                await ProcessWorkflowReleaseAsync(
                    execution,
                    cancellationToken);

                return;
            }

            if (!execution.IsExpanded)
            {
                await executionRepository.CreateReleaseChildrenAsync(
                    execution.ExecutionId);

                await executionRepository.MarkExpandedAsync(
                    execution.ExecutionId);
            }

            var testCases =
                await executionRepository.GetExecutionTestCasesAsync(
                    execution.ExecutionId);

            if (testCases.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Release execution contains no Test Cases. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"ReleaseId={execution.EntityId}");
            }

            await LogInformationAsync(
                $"Release Test Cases loaded. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"TestCaseCount={testCases.Count}");

            foreach (var testCase in testCases)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var claimed =
                    await executionRepository.TryMarkTestCaseInProgressAsync(
                        testCase.ExecutionTestCaseId);

                if (!claimed)
                {
                    await LogInformationAsync(
                        $"Test Case already claimed or processed. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}");

                    continue;
                }

                try
                {
                    await ProcessTestCaseAsync(
                        execution,
                        testCase.TestCaseAssignmentId,
                        cancellationToken,
                        testCase.ExecutionTestCaseId);

                    var completed =
                        await executionRepository.CompleteExecutionTestCaseAsync(
                            testCase.ExecutionTestCaseId,
                            (int)ExecutionStatus.Completed);

                    if (!completed)
                    {
                        throw new InvalidOperationException(
                            $"Unable to mark Test Case Completed. " +
                            $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}");
                    }

                    await LogInformationAsync(
                        $"Release Test Case completed. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}");
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    await LogErrorAsync(
                        $"Release Test Case failed. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}",
                        ex);

                    var failed =
                        await executionRepository.CompleteExecutionTestCaseAsync(
                            testCase.ExecutionTestCaseId,
                            (int)ExecutionStatus.Failed);

                    if (!failed)
                    {
                        throw new InvalidOperationException(
                            $"Unable to mark Test Case Failed. " +
                            $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}",
                            ex);
                    }
                }
            }

            var completion =
                await executionRepository.EvaluateRootCompletionAsync(
                    execution.ExecutionId);

            await LogInformationAsync(
                $"Release execution evaluated. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"IsFinalized={completion.IsFinalized}, " +
                $"ExecutionStatusId={completion.ExecutionStatusId}");
        }

        private async Task ProcessWorkflowReleaseAsync(
            Automation.Execution.Worker.Models.Execution execution,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var scope =
                _serviceProvider.CreateScope();

            var workflowExecutionService =
                scope.ServiceProvider
                    .GetRequiredService<IWorkflowExecutionService>();

            await LogInformationAsync(
                $"Starting Workflow Release execution. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"ReleaseId={execution.EntityId}");

            var result =
                await workflowExecutionService.ExecuteAsync(
                    execution.ExecutionId,
                    cancellationToken);

            await LogInformationAsync(
                $"Workflow Release execution processed. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"WorkflowState={result.WorkflowState}, " +
                $"IsFinalized={result.IsFinalized}, " +
                $"RequiresRecovery={result.RequiresRecovery}, " +
                $"ExecutedTestCaseCount={result.ExecutedTestCaseCount}");
        }

        private async Task ProcessTestSuiteAsync(
            Automation.Execution.Worker.Models.Execution execution,
            IExecutionRepository executionRepository,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await LogInformationAsync(
                $"Processing Test Suite execution. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"TestSuiteId={execution.EntityId}");

            if (!execution.IsExpanded)
            {
                await executionRepository.CreateTestSuiteChildrenAsync(
                    execution.ExecutionId);

                await executionRepository.MarkExpandedAsync(
                    execution.ExecutionId);
            }

            var testCases =
                await executionRepository.GetExecutionTestCasesAsync(
                    execution.ExecutionId);

            if (testCases.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Test Suite execution contains no Test Cases. " +
                    $"ExecutionId={execution.ExecutionId}, " +
                    $"TestSuiteId={execution.EntityId}");
            }

            foreach (var testCase in testCases)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var claimed =
                    await executionRepository.TryMarkTestCaseInProgressAsync(
                        testCase.ExecutionTestCaseId);

                if (!claimed)
                {
                    await LogInformationAsync(
                        $"Test Case already claimed or processed. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}");

                    continue;
                }

                try
                {
                    await ProcessTestCaseAsync(
                        execution,
                        testCase.TestCaseAssignmentId,
                        cancellationToken,
                        testCase.ExecutionTestCaseId);

                    var completed =
                        await executionRepository.CompleteExecutionTestCaseAsync(
                            testCase.ExecutionTestCaseId,
                            (int)ExecutionStatus.Completed);

                    if (!completed)
                    {
                        throw new InvalidOperationException(
                            $"Unable to mark Test Case Completed. " +
                            $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}");
                    }

                    await LogInformationAsync(
                        $"Test Case completed successfully. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}");
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    await LogErrorAsync(
                        $"Test Case execution failed. " +
                        $"ExecutionId={execution.ExecutionId}, " +
                        $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}",
                        ex);

                    var failed =
                        await executionRepository.CompleteExecutionTestCaseAsync(
                            testCase.ExecutionTestCaseId,
                            (int)ExecutionStatus.Failed);

                    if (!failed)
                    {
                        throw new InvalidOperationException(
                            $"Unable to mark Test Case Failed. " +
                            $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}",
                            ex);
                    }
                }
            }

            var completion =
                await executionRepository.EvaluateRootCompletionAsync(
                    execution.ExecutionId);

            await LogInformationAsync(
                $"Test Suite execution evaluated. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"IsFinalized={completion.IsFinalized}, " +
                $"ExecutionStatusId={completion.ExecutionStatusId}");
        }

        private async Task ProcessTestCaseAsync(
            Automation.Execution.Worker.Models.Execution execution,
            int testCaseAssignmentId,
            CancellationToken cancellationToken,
            int? executionTestCaseId = null)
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
                    $"TestCaseAssignmentId={testCaseAssignmentId}");

                /*
                 * Test Case Execution.EntityId contains
                 * TestCaseAssignmentId, not TestCaseId.
                 */
                testCaseData =
                    await executionRepository
                        .GetTestCaseExecutionDataAsync(
                            testCaseAssignmentId);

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
                    $"TestCaseAssignmentId={testCaseAssignmentId}, ",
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

            await LogInformationAsync(
                $"Executing Test Case. " +
                $"ExecutionId={execution.ExecutionId}, " +
                $"TestCaseAssignmentId={testCaseAssignmentId}, " +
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

                            ExecutionTestCaseId = executionTestCaseId,

                            TestCaseAssignmentId =
                                testCaseAssignmentId,

                            UseLoginAliases = true,

                            AccessToken =
                                tokenGenerator
                                    .GenerateTestRunnerToken()
                        },
                        cancellationToken);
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
                        executionResult,
                        executionTestCaseId);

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
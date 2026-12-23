using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Automation.Execution.Worker.TestRunner;
using Automation.Execution.Worker.Helpers;
using Shared.Data.Models;

namespace Automation.Execution.Worker.Services
{
    public class WorkflowExecutionService : IWorkflowExecutionService
    {
        private readonly IExecutionRepository _repository;
        private readonly ITestRunner _runner;
        private readonly ServiceTokenGenerator _tokenGenerator;
        private readonly ILogger<WorkflowExecutionService> _logger;

        private const int WorkflowLeaseSeconds = 120;

        private static readonly TimeSpan WorkflowLeaseRenewInterval =
            TimeSpan.FromSeconds(30);

        public WorkflowExecutionService(
            IExecutionRepository repository,
            ITestRunner runner,
            ServiceTokenGenerator tokenGenerator,
            ILogger<WorkflowExecutionService> logger)
        {
            _repository = repository;
            _runner = runner;
            _tokenGenerator = tokenGenerator;
            _logger = logger;
        }

        public async Task<WorkflowExecutionResult> ExecuteAsync(
            int releaseExecutionId,
            CancellationToken cancellationToken)
        {
            if (releaseExecutionId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(releaseExecutionId));
            }

            cancellationToken.ThrowIfCancellationRequested();

            var lease =
                await _repository.TryAcquireWorkflowLeaseAsync(
                    releaseExecutionId,
                    WorkflowLeaseSeconds);

            if (lease == null)
            {
                _logger.LogInformation(
                    "Workflow execution is already owned. " +
                    "ExecutionId={ExecutionId}",
                    releaseExecutionId);

                return new WorkflowExecutionResult
                {
                    ReleaseExecutionId = releaseExecutionId,
                    WorkflowState = "Running",
                    IsFinalized = false,
                    RequiresRecovery = true,
                    ExecutedTestCaseCount = 0
                };
            }

            using var executionCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken);

            using var renewalCancellation =
                new CancellationTokenSource();

            Exception? renewalFailure = null;

            var renewalTask = RenewWorkflowLeaseAsync(
                releaseExecutionId,
                lease.WorkflowLeaseToken,
                executionCancellation,
                renewalCancellation.Token,
                ex => renewalFailure = ex);

            try
            {
                _logger.LogInformation(
                    "Workflow lease acquired. " +
                    "ExecutionId={ExecutionId}, " +
                    "LeaseToken={LeaseToken}",
                    releaseExecutionId,
                    lease.WorkflowLeaseToken);

                var result =
                    await ExecuteCoreAsync(
                        releaseExecutionId,
                        lease.WorkflowLeaseToken,
                        executionCancellation.Token);

                executionCancellation.Token.ThrowIfCancellationRequested();

                if (renewalFailure != null)
                {
                    throw new InvalidOperationException(
                        "Workflow lease renewal failed.",
                        renewalFailure);
                }

                return result;
            }
            catch (OperationCanceledException)
                when (renewalFailure != null)
            {
                throw new InvalidOperationException(
                    "Workflow execution stopped because " +
                    "lease ownership could not be maintained.",
                    renewalFailure);
            }
            finally
            {
                renewalCancellation.Cancel();

                try
                {
                    await renewalTask;
                }
                catch (OperationCanceledException)
                    when (renewalCancellation.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Workflow lease renewal task failed. " +
                        "ExecutionId={ExecutionId}",
                        releaseExecutionId);
                }

                try
                {
                    var released =
                        await _repository.ReleaseWorkflowLeaseAsync(
                            releaseExecutionId,
                            lease.WorkflowLeaseToken);

                    _logger.LogInformation(
                        "Workflow lease release attempted. " +
                        "ExecutionId={ExecutionId}, " +
                        "Released={Released}",
                        releaseExecutionId,
                        released);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Unable to release workflow lease. " +
                        "ExecutionId={ExecutionId}",
                        releaseExecutionId);
                }
            }
        }

        private async Task RenewWorkflowLeaseAsync(
            int releaseExecutionId,
            Guid leaseToken,
            CancellationTokenSource executionCancellation,
            CancellationToken renewalCancellationToken,
            Action<Exception> onRenewalFailure)
        {
            using var timer =
                new PeriodicTimer(WorkflowLeaseRenewInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(
                    renewalCancellationToken))
                {
                    try
                    {
                        var renewed =
                            await _repository.RenewWorkflowLeaseAsync(
                                releaseExecutionId,
                                leaseToken,
                                WorkflowLeaseSeconds);

                        if (!renewed)
                        {
                            throw new InvalidOperationException(
                                $"Workflow lease ownership was lost. " +
                                $"ExecutionId={releaseExecutionId}");
                        }

                        _logger.LogDebug(
                            "Workflow lease renewed. " +
                            "ExecutionId={ExecutionId}",
                            releaseExecutionId);
                    }
                    catch (Exception ex)
                    {
                        onRenewalFailure(ex);

                        _logger.LogError(
                            ex,
                            "Workflow lease renewal failed. " +
                            "ExecutionId={ExecutionId}",
                            releaseExecutionId);

                        executionCancellation.Cancel();

                        return;
                    }
                }
            }
            catch (OperationCanceledException)
                when (renewalCancellationToken.IsCancellationRequested)
            {
            }
        }

        private async Task<WorkflowExecutionResult> ExecuteCoreAsync(
            int releaseExecutionId,
            Guid workflowLeaseToken,
            CancellationToken cancellationToken)
        {
            var execution =
                await _repository.GetByIdAsync(releaseExecutionId)
                ?? throw new InvalidOperationException(
                    $"ExecutionId={releaseExecutionId} was not found.");

            if (execution.ExecutionTypeId != ExecutionType.Release)
            {
                throw new InvalidOperationException(
                    $"ExecutionId={releaseExecutionId} is not a Release.");
            }

            if (execution.ExecutionStatusId !=
                (int)ExecutionStatus.InProgress)
            {
                throw new InvalidOperationException(
                    $"ExecutionId={releaseExecutionId} is not InProgress.");
            }

            var workflow =
                await _repository.GetReleaseWorkflowAsync(
                    execution.EntityId);

            if (workflow?.IsEnabled != true)
            {
                throw new InvalidOperationException(
                    $"ReleaseId={execution.EntityId} has no enabled workflow.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (!execution.IsExpanded)
            {
                await _repository.CreateWorkflowReleaseChildrenAsync(
                    releaseExecutionId);

                cancellationToken.ThrowIfCancellationRequested();

                await _repository.MarkExpandedAsync(
                    releaseExecutionId);
            }

            var executedCount = 0;

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var advance =
                    await _repository.AdvanceWorkflowAsync(
                        releaseExecutionId);

                cancellationToken.ThrowIfCancellationRequested();

                if (advance.WorkflowState == "NeedsCreation")
                {
                    if (!advance.StepOrder.HasValue)
                    {
                        throw new InvalidOperationException(
                            "Workflow step order is missing.");
                    }

                    await _repository.CreateWorkflowTestCaseChildrenAsync(
                        releaseExecutionId,
                        advance.StepOrder.Value);

                    continue;
                }

                if (advance.WorkflowState is "Completed" or "Stopped")
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await _repository.FinalizeWorkflowAsync(
                        releaseExecutionId,
                        advance.WorkflowState,
                        workflowLeaseToken);

                    cancellationToken.ThrowIfCancellationRequested();

                    await _repository.CreateWorkflowReportRequestAsync(
                        releaseExecutionId);

                    return new WorkflowExecutionResult
                    {
                        ReleaseExecutionId = releaseExecutionId,
                        WorkflowState = advance.WorkflowState,
                        IsFinalized = true,
                        RequiresRecovery = false,
                        ExecutedTestCaseCount = executedCount
                    };
                }

                if (advance.WorkflowState != "Running")
                {
                    throw new InvalidOperationException(
                        $"Unexpected workflow state: {advance.WorkflowState}");
                }

                var allTestCases =
                    await _repository.GetExecutionTestCasesAsync(
                        releaseExecutionId);

                var eligible =
                    allTestCases
                        .Where(x =>
                            advance.EligibleExecutionTestCaseIds.Contains(
                                x.ExecutionTestCaseId))
                        .ToList();

                if (eligible.Count !=
                    advance.EligibleExecutionTestCaseIds.Count)
                {
                    throw new InvalidOperationException(
                        $"Eligible Test Case resolution is incomplete. " +
                        $"ExecutionId={releaseExecutionId}");
                }

                if (eligible.Count == 0)
                {
                    return new WorkflowExecutionResult
                    {
                        ReleaseExecutionId = releaseExecutionId,
                        WorkflowState = "Running",
                        IsFinalized = false,
                        RequiresRecovery = true,
                        ExecutedTestCaseCount = executedCount
                    };
                }

                var step =
                    workflow.Steps.FirstOrDefault(
                        x => x.StepId == advance.ReleaseWorkflowStepId);

                if (step == null)
                {
                    throw new InvalidOperationException(
                        "Workflow step configuration was not found.");
                }

                if (string.Equals(
                    step.ExecutionMode,
                    "Parallel",
                    StringComparison.OrdinalIgnoreCase))
                {
                    var tasks =
                        eligible.Select(x =>
                            ExecuteTestCaseAsync(
                                execution,
                                x,
                                workflowLeaseToken,
                                cancellationToken));

                    var results = await Task.WhenAll(tasks);

                    executedCount += results.Count(x => x);
                }
                else if (string.Equals(
                    step.ExecutionMode,
                    "Sequential",
                    StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var testCase in eligible)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        if (await ExecuteTestCaseAsync(
                            execution,
                            testCase,
                            workflowLeaseToken,
                            cancellationToken))
                        {
                            executedCount++;
                        }
                    }
                }
                else
                {
                    throw new InvalidOperationException(
                        $"Unsupported ExecutionMode={step.ExecutionMode}");
                }
            }
        }

        private async Task<bool> ExecuteTestCaseAsync(
            Automation.Execution.Worker.Models.Execution execution,
            ExecutionTestCaseModel testCase,
            Guid workflowLeaseToken,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var claimed =
                await _repository.TryMarkTestCaseInProgressAsync(
                    testCase.ExecutionTestCaseId,
                    workflowLeaseToken);

            if (!claimed)
            {
                return false;
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var data =
                    await _repository.GetTestCaseExecutionDataAsync(
                        testCase.TestCaseAssignmentId);

                if (string.IsNullOrWhiteSpace(data.ActiveLocationPath) ||
                    string.IsNullOrWhiteSpace(data.EntryAssembly) ||
                    string.IsNullOrWhiteSpace(data.EntryClass) ||
                    string.IsNullOrWhiteSpace(data.EntryMethod))
                {
                    throw new InvalidOperationException(
                        $"TestCaseAssignmentId={testCase.TestCaseAssignmentId} " +
                        "has incomplete runtime metadata.");
                }

                cancellationToken.ThrowIfCancellationRequested();

                var results =
                    await _runner.RunAsync(
                        new TestRunRequest
                        {
                            LibsPath = data.ActiveLocationPath,
                            Library = data.EntryAssembly,
                            ClassName = data.EntryClass,
                            MethodName = data.EntryMethod,
                            Browser = execution.Browser,
                            EnvironmentId = execution.EnvironmentId,

                            ExecutionId = execution.ExecutionId,
                            ExecutionTestCaseId = testCase.ExecutionTestCaseId,
                            TestCaseAssignmentId = testCase.TestCaseAssignmentId,
                            WorkflowLeaseToken = workflowLeaseToken,

                            UseLoginAliases = true,
                            AccessToken = _tokenGenerator.GenerateTestRunnerToken()
                        },
                        cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                if (results == null || results.Count == 0)
                {
                    throw new InvalidOperationException(
                        "TestRunner returned no results.");
                }

                var hasFailure = false;

                foreach (var result in results)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var durationSeconds = result.DurationSeconds;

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
                        !string.IsNullOrWhiteSpace(result.ErrorMessage)
                            ? result.ErrorMessage
                            : result.Message;

                    var executionResult = new TestExecutionResult
                    {
                        QueueId = result.QueueId,
                        Name = result.Name,
                        ClassName = result.ClassName,
                        Outcome = result.Outcome,
                        Status = result.Outcome.ToString(),
                        Message = result.Message,
                        ErrorMessage = errorMessage ?? string.Empty,
                        StartTime = result.StartTime,
                        EndTime = result.EndTime,
                        DurationSeconds = durationSeconds,
                        WasIsolated = result.WasIsolated
                    };

                    await _repository.SaveExecutionResultAsync(
                        execution.ExecutionId,
                        executionResult,
                        testCase.ExecutionTestCaseId,
                        workflowLeaseToken);

                    if (result.Outcome != TestOutcome.Passed)
                    {
                        hasFailure = true;
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                var statusId =
                    hasFailure
                        ? (int)ExecutionStatus.Failed
                        : (int)ExecutionStatus.Completed;

                var completed =
                    await _repository.CompleteExecutionTestCaseAsync(
                        testCase.ExecutionTestCaseId,
                        statusId,
                        workflowLeaseToken: workflowLeaseToken);

                if (!completed)
                {
                    throw new InvalidOperationException(
                        $"Unable to complete ExecutionTestCaseId=" +
                        $"{testCase.ExecutionTestCaseId}");
                }

                return true;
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
                    "Workflow Test Case failed. " +
                    "ExecutionId={ExecutionId}, " +
                    "ExecutionTestCaseId={ExecutionTestCaseId}",
                    execution.ExecutionId,
                    testCase.ExecutionTestCaseId);

                cancellationToken.ThrowIfCancellationRequested();

                var failed =
                    await _repository.CompleteExecutionTestCaseAsync(
                        testCase.ExecutionTestCaseId,
                        (int)ExecutionStatus.Failed,
                        workflowLeaseToken: workflowLeaseToken);

                if (!failed)
                {
                    throw new InvalidOperationException(
                        $"Unable to mark Workflow Test Case Failed. " +
                        $"ExecutionTestCaseId={testCase.ExecutionTestCaseId}");
                }

                return true;
            }
        }
    }
}
using Automation.Execution.Worker.Interfaces;
using Automation.Execution.Worker.Models;
using Microsoft.Data.SqlClient;

namespace Automation.Execution.Worker.Workers
{
    public class WorkflowReconciliationWorker : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<WorkflowReconciliationWorker> _logger;

        private static readonly TimeSpan PollInterval =
            TimeSpan.FromSeconds(30);

        private const int BatchSize = 1;
        private const int LeaseSeconds = 120;
        private const int MaxAttempts = 5;
        private const int DeferSeconds = 30;

        public WorkflowReconciliationWorker(
            IServiceProvider serviceProvider,
            ILogger<WorkflowReconciliationWorker> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "WorkflowReconciliationWorker started.");

            using var timer = new PeriodicTimer(PollInterval);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    try
                    {
                        await ReconcileAsync(stoppingToken);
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
                            "Workflow reconciliation polling failed.");
                    }
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
            }
            finally
            {
                _logger.LogInformation(
                    "WorkflowReconciliationWorker stopped.");
            }
        }

        private async Task ReconcileAsync(
            CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();

            var repository =
                scope.ServiceProvider
                    .GetRequiredService<IExecutionRepository>();

            await repository.RegisterActiveWorkflowRecoveriesAsync();

            await repository.ExpireExhaustedWorkflowRecoveriesAsync(
                MaxAttempts);

            var recoveries =
                await repository.ClaimPendingWorkflowRecoveriesAsync(
                    BatchSize,
                    LeaseSeconds,
                    MaxAttempts);

            foreach (var recovery in recoveries)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await ReconcileExecutionAsync(
                    repository,
                    recovery,
                    cancellationToken);
            }
        }

        private async Task ReconcileExecutionAsync(
            IExecutionRepository repository,
            ExecutionWorkflowRecoveryModel recovery,
            CancellationToken cancellationToken)
        {
            var releaseExecutionId = recovery.ExecutionId;

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var execution =
                    await repository.GetByIdAsync(releaseExecutionId);

                if (execution == null)
                {
                    throw new InvalidOperationException(
                        $"Workflow Release execution not found. " +
                        $"ExecutionId={releaseExecutionId}");
                }

                if (execution.ExecutionTypeId != ExecutionType.Release)
                {
                    throw new InvalidOperationException(
                        $"ExecutionId={releaseExecutionId} is not a Release.");
                }

                if (IsTerminal(execution.ExecutionStatusId))
                {
                    await repository.CreateWorkflowReportRequestAsync(
                        releaseExecutionId);

                    await repository.MarkWorkflowRecoverySucceededAsync(
                        recovery.ExecutionWorkflowRecoveryId,
                        recovery.LeaseToken);

                    _logger.LogInformation(
                        "Terminal Workflow Release reconciled. " +
                        "ExecutionId={ExecutionId}",
                        releaseExecutionId);

                    return;
                }

                if (execution.ExecutionStatusId !=
                    (int)ExecutionStatus.InProgress)
                {
                    throw new InvalidOperationException(
                        $"Workflow Release has an unexpected status. " +
                        $"ExecutionId={releaseExecutionId}, " +
                        $"StatusId={execution.ExecutionStatusId}");
                }

                var workflow =
                    await repository.GetReleaseWorkflowAsync(
                        execution.EntityId);

                if (workflow?.IsEnabled != true)
                {
                    throw new InvalidOperationException(
                        $"Enabled workflow not found. " +
                        $"ReleaseId={execution.EntityId}");
                }

                /*
                 * Check whether another worker acquired
                 * workflow ownership after this recovery
                 * attempt was claimed.
                 *
                 * The SQL procedure validates the active
                 * workflow lease before deferring.
                 */
                if (await TryDeferForActiveOwnerAsync(
                    repository,
                    recovery))
                {
                    return;
                }

                cancellationToken.ThrowIfCancellationRequested();

                var testCases =
                    await repository.GetExecutionTestCasesAsync(
                        releaseExecutionId);

                var inProgressCount =
                    testCases.Count(x =>
                        x.ExecutionStatusId ==
                            (int)ExecutionStatus.InProgress);

                if (inProgressCount > 0)
                {
                    _logger.LogWarning(
                        "Workflow contains Test Cases requiring " +
                        "interrupted-execution reconciliation. " +
                        "ExecutionId={ExecutionId}, " +
                        "InProgressTestCaseCount={Count}",
                        releaseExecutionId,
                        inProgressCount);

                    throw new InvalidOperationException(
                        $"Workflow ExecutionId={releaseExecutionId} " +
                        $"contains {inProgressCount} InProgress Test Cases. " +
                        "Automatic NUnit retry is not safe.");
                }

                var advance =
                    await repository.AdvanceWorkflowAsync(
                        releaseExecutionId);

                if (advance.WorkflowState is "Completed" or "Stopped")
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await repository.CreateWorkflowReportRequestAsync(
                        releaseExecutionId);

                    await repository.MarkWorkflowRecoverySucceededAsync(
                        recovery.ExecutionWorkflowRecoveryId,
                        recovery.LeaseToken);

                    _logger.LogInformation(
                        "Workflow finalized during reconciliation. " +
                        "ExecutionId={ExecutionId}, State={State}",
                        releaseExecutionId,
                        advance.WorkflowState);

                    return;
                }

                if (advance.WorkflowState is "Running" or "NeedsCreation")
                {
                    _logger.LogWarning(
                        "Workflow requires execution resumption. " +
                        "ExecutionId={ExecutionId}, " +
                        "State={State}, " +
                        "StepOrder={StepOrder}, " +
                        "EligibleTestCaseCount={Count}",
                        releaseExecutionId,
                        advance.WorkflowState,
                        advance.StepOrder,
                        advance.EligibleExecutionTestCaseIds.Count);

                    /*
                     * Ownership may have changed while
                     * workflow progression was evaluated.
                     */
                    if (await TryDeferForActiveOwnerAsync(
                        repository,
                        recovery))
                    {
                        return;
                    }

                    /*
                     * No active workflow owner exists.
                     *
                     * Do not execute NUnit until execution
                     * fencing and safe resumption are implemented.
                     */
                    throw new InvalidOperationException(
                        $"Workflow ExecutionId={releaseExecutionId} " +
                        "requires controlled execution resumption. " +
                        "No active workflow owner was found.");
                }

                throw new InvalidOperationException(
                    $"Unexpected workflow reconciliation state. " +
                    $"ExecutionId={releaseExecutionId}, " +
                    $"State={advance.WorkflowState}");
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
                    "Workflow reconciliation failed. " +
                    "ExecutionId={ExecutionId}, Attempt={Attempt}",
                    releaseExecutionId,
                    recovery.AttemptCount);

                var isPermanent =
                    IsPermanentRecoveryFailure(ex);

                try
                {
                    var failure =
                        await repository.RecordWorkflowRecoveryFailureAsync(
                            recovery.ExecutionWorkflowRecoveryId,
                            recovery.LeaseToken,
                            ex.ToString(),
                            isPermanent,
                            MaxAttempts);

                    _logger.LogWarning(
                        "Workflow recovery attempt recorded. " +
                        "ExecutionId={ExecutionId}, " +
                        "Status={Status}, " +
                        "Attempt={Attempt}, " +
                        "RetryDelaySeconds={Delay}",
                        releaseExecutionId,
                        failure.RecoveryStatus,
                        failure.AttemptCount,
                        failure.RetryDelaySeconds);
                }
                catch (Exception recordException)
                {
                    _logger.LogError(
                        recordException,
                        "Unable to record workflow recovery failure. " +
                        "ExecutionId={ExecutionId}",
                        releaseExecutionId);
                }
            }
        }

        private async Task<bool> TryDeferForActiveOwnerAsync(
            IExecutionRepository repository,
            ExecutionWorkflowRecoveryModel recovery)
        {
            try
            {
                var deferred =
                    await repository.DeferWorkflowRecoveryAsync(
                        recovery.ExecutionWorkflowRecoveryId,
                        recovery.LeaseToken,
                        DeferSeconds);

                if (deferred)
                {
                    _logger.LogInformation(
                        "Workflow recovery deferred because " +
                        "another worker owns the execution. " +
                        "ExecutionId={ExecutionId}, " +
                        "RecoveryId={RecoveryId}, " +
                        "DelaySeconds={Delay}",
                        recovery.ExecutionId,
                        recovery.ExecutionWorkflowRecoveryId,
                        DeferSeconds);
                }

                return deferred;
            }
            catch (SqlException ex) when (ex.Number == 60012)
            {
                /*
                 * SQL confirms no active workflow owner.
                 * Continue with normal reconciliation.
                 */
                return false;
            }
        }

        private static bool IsTerminal(int executionStatusId)
        {
            return executionStatusId ==
                       (int)ExecutionStatus.Completed
                || executionStatusId ==
                       (int)ExecutionStatus.Failed
                || executionStatusId ==
                       (int)ExecutionStatus.Cancelled;
        }

        private static bool IsPermanentRecoveryFailure(
            Exception exception)
        {
            if (exception is SqlException sqlException)
            {
                return sqlException.Number is
                    52002 or
                    52003 or
                    52004 or
                    54002 or
                    54003 or
                    54004 or
                    54005 or
                    54006 or
                    54007 or
                    57002 or
                    57003 or
                    57004 or
                    59004 or
                    59006 or
                    59007;
            }

            return false;
        }
    }
}
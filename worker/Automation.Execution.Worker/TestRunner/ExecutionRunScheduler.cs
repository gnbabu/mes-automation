using Automation.Execution.Worker.Models;

namespace Automation.Execution.Worker.TestRunner
{
    public sealed class ExecutionRunScheduler
    {
        private readonly object _gate = new();

        private readonly HashSet<int> _running = new();

        public ExecutionRunScheduler(int maxParallelRuns)
        {
            MaxParallelRuns = Math.Max(1, maxParallelRuns);
        }

        public int MaxParallelRuns { get; }

        public int RunningCount
        {
            get
            {
                lock (_gate)
                {
                    return _running.Count;
                }
            }
        }

        public bool HasFreeSlot
        {
            get
            {
                lock (_gate)
                {
                    return _running.Count < MaxParallelRuns;
                }
            }
        }

        public bool IsRunning(int executionId)
        {
            lock (_gate)
            {
                return _running.Contains(executionId);
            }
        }

        public bool TryReserve(Automation.Execution.Worker.Models.Execution execution)
        {
            lock (_gate)
            {
                if (_running.Count >= MaxParallelRuns)
                {
                    return false;
                }

                if (_running.Contains(execution.ExecutionId))
                {
                    return false;
                }

                _running.Add(execution.ExecutionId);

                return true;
            }
        }

        public void Release(int executionId)
        {
            lock (_gate)
            {
                _running.Remove(executionId);
            }
        }
    }
}
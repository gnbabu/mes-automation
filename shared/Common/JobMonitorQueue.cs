using Shared.Data.Models;
using Shared.Helpers;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace Shared.Common
{
    public sealed class JobMonitorQueue
    {
        private readonly ConcurrentDictionary<Guid, MonitoredJob> _active = new();
        private readonly AsyncAutoResetEventHelper _signal = new();

        public bool TryAdd(MonitoredJob job)
        {
            var added = _active.TryAdd(job.JobRunId, job);
            if (added) _signal.Set();               // wake the monitor
            return added;
        }

        public IReadOnlyCollection<MonitoredJob> Snapshot() => _active.Values.ToList();

        public bool TryRemove(Guid runId) => _active.TryRemove(runId, out _);

        // Monitor will await this when nothing to do
        public Task WaitForWorkAsync(CancellationToken ct) => _signal.WaitAsync(ct);

        public bool HasWork => !_active.IsEmpty;
    }

}

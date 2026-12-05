using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class MonitoredJob
    {
        public Guid JobRunId { get; init; }
        public string AgentJobName { get; init; } = default!;
        public DateTime StartedUtc { get; init; } = DateTime.UtcNow;
    }
}

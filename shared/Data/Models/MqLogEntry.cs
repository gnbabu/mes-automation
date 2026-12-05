using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class MqLogEntry
    {
        public required Guid ThreadId { get; init; }
        public required Guid CreatedBy { get; init; }
        public required string Priority { get; init; }
        public required string Message { get; init; }
        public required string ProcessName { get; init; }
        public DateTime CreatedOnUtc { get; init; } = DateTime.UtcNow;
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class EligibilityQueueMetaData
    {
        public Guid MessageId { get; init; }
        public int EligibilityQueueId { get; init; }
        public DateTimeOffset CreatedUtc { get; init; } = DateTimeOffset.UtcNow;
    }
}

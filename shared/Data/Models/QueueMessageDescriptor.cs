using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class QueueMessageDescriptor
    {
        public string? MessageId { get; init; }
        public string? TenantId { get; init; }
        // Add other fields if you need them later (e.g., queue name)
    }

}

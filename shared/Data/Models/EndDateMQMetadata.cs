using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class EndDateMQMetadata
    {
        public int stgproviderregistrationloadId { get; init; }
        public string? registrationId { get; init; }
        public int? providerregistrationloadId { get; init; } = default!;
    }
}

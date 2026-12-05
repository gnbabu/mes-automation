using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class ProviderStagingRow
    {
        public long Id { get; init; }
        public string ProviderId { get; init; } = "";
        public string Npi { get; init; } = "";
        public string Action { get; init; } = "";
        public string ProcessState { get; init; } = "";
        public DateTimeOffset UpdatedAt { get; init; }
        public string CorrelationId { get; init; } = "";

    }
}

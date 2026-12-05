using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class ProviderMessageRow
    {
        public string? MessageId { get; set; }
        public string? TenantId { get; set; }
        public string? RawJsonPayload { get; set; }
    }

}

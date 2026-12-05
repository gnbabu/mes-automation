using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class BatchFileMetadata
    {
        public string FileName { get; set; } = string.Empty;
        public Guid? MessageId { get; set; }
    }
}

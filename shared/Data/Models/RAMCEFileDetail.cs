using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class RAMCEFileDetail
    {
        public string? FileName { get; set; }
        public Guid JobId { get; set; }
        public Guid? MessageId { get; set; }
        public string? ErrorMessage { get; set; }

    }
}

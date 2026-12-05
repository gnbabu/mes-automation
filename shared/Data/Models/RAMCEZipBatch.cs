using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public class RAMCEZipBatch
    {
        public long ZipBatchId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public string ZipFileName { get; set; } = string.Empty;
        public int FileCount { get; set; }
        public int BatchNumber { get; set; }
        public string? S3Key { get; set; }
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedDateTime { get; set; }
    }
}

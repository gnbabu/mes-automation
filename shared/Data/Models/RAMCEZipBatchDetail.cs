using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public class RAMCEZipBatchDetail
    {
        public long ZipBatchDetailId { get; set; }
        public long ZipBatchId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public Guid? MessageId { get; set; }
        public Guid? CreatedBy { get; set; }
        public DateTime CreatedDateTime { get; set; }
    }
}

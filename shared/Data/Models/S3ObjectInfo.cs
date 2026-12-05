using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public class S3ObjectInfo
    {
        public string Key { get; set; } = string.Empty;

        public long Size { get; set; }

        public DateTime LastModified { get; set; }

        public string ETag { get; set; } = string.Empty;
        public string InboundPrefix { get; set; } = string.Empty;
    }
}

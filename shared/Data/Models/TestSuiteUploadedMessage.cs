using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shared.Data.Models
{
    public sealed class TestSuiteUploadedMessage
    {
        public Guid MessageId { get; set; }

        public int TestSuiteId { get; set; }

        public int DocumentId { get; set; }

        public string TestSuiteName { get; set; } = string.Empty;

        public string Version { get; set; } = string.Empty;

        public string StorageProvider { get; set; } = string.Empty;

        public string StoragePath { get; set; } = string.Empty;

        public string Sha256Hash { get; set; } = string.Empty;

        public Guid CreatedBy { get; set; }

        public DateTime CreatedDateTime { get; set; }
    }
}

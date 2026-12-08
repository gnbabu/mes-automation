using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class S3Options
    {
        public bool Enabled { get; init; } = true;
        public string Region { get; init; } = "us-east-2"; // Ohio by default
        public string BucketName { get; init; } = "";
        public string SubBucketName { get; init; } = "";
        public string SubBucketNameIncomingTestSuite { get; init; } = "";
        public string SubBucketNameProcessingTestSuite { get; init; } = "";
        public string SubBucketNameArchiveTestSuite { get; init; } = "";
        public string SubBucketNameActiveTestSuite { get; init; } = "";
        public string SubBucketNameUserPhoto { get; init; } = "";
        public string SubBucketNameExecutionScreenshot { get; init; } = "";
        public string SubBucketExtractName { get; init; } = "";
        public string ArchiveSubBucketName { get; init; } = "";
        public string? KmsKeyId { get; init; } = null;     // use for SSE-KMS; otherwise null for AES256
        public bool UseKms { get; init; } = false;
        public int MultipartThresholdMB { get; init; } = 8; // use multipart above this size
        public int PartSizeMB { get; init; } = 8;           // multipart part size
        public int DefaultExpiryMinutes { get; init; } = 30;
        public bool OverwriteExisting { get; init; } = true; // allow overwrite by default
        public string InboundPrefix { get; set; } = string.Empty;
    }

}

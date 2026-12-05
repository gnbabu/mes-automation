using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class MQMessageEntry
    {
        public Guid? msgID { get; init; }
        public string? s3Bucket { get; init; }
        public string? s3Key { get; init; }
        public string? s3VersionId { get; init; }
        public string? s3Status { get; init; }
        public string? rabbitMQName { get; init; }

        public string? sourceSystem { get; init; }
        public string? sourceFileName { get; init; }
        public string? contentSHA256 { get; init; }
        public Guid CreatedBy { get; init; }
        public DateTime CreatedOn { get; init; }
        public Guid? UpdatedBy { get; init; }
        public DateTime? UpdatedOn { get; init; }
        public string? si_transaction_key { get; init; }
    }
}

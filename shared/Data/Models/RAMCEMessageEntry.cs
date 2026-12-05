using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class RAMCEMessageEntry
    {
        public Guid? msgID { get; init; }
        public string? s3Bucket { get; init; }
        public string? s3Key { get; init; }
        public string? s3Status { get; init; }
        public string? rabbitMQName { get; init; }

        public string? sourceSystem { get; init; }
        public string? sourceFileName { get; init; }
        public string? contentSHA256 { get; init; }
        public Guid CreatedBy { get; init; }
        public DateTime CreatedOn { get; init; }
        public Guid? UpdatedBy { get; init; }
        public DateTime? UpdatedOn { get; init; }
        public string? MEDICAID_ID { get; init; }
        public string? NPI { get; init; }
        public string? RANumber { get; init; }
        public DateTime? RADate { get; init; }
        public Guid? UUID { get; init; }
        public IEnumerable<string>? ICNS { get; init; }
        public string? TAXID { get; init; }
        public string? SENDERID { get; init; }
        public string? EdiTransactionType { get; init; }
        public string? DocumentName { get; init; }
        public string? DocumentType { get; init; }
        public string? ReceiverID { get; init; }

        public int? DocID { get; init; }

    }
}

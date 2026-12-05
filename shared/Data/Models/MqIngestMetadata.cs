using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class MqIngestMetadata
    {
        public Guid MessageId { get; init; }
        public Guid? CorrelationId { get; init; }
        public string? Bucket { get; init; } = default!;
        public string? Key { get; init; } = default!;
        public string? VersionId { get; init; }
        public string? Sha256 { get; init; } = default!;
        public string SourceSystem { get; init; } = "evv";
        public string? SourceFile { get; init; } = default!;
        public long? SizeBytes { get; init; }
        public string? ContentType { get; init; }
        public DateTimeOffset CreatedUtc { get; init; } = DateTimeOffset.UtcNow;
    }
}

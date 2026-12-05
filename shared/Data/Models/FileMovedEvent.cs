using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class FileMovedEvent
    {
        public string FileName { get; init; } = string.Empty;
        public string SourcePath { get; init; } = string.Empty;
        public string DestinationPath { get; init; } = string.Empty;
        public DateTime MovedUtc { get; init; }
    }

}

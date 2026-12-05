using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class WorkersOptions
    {
        public WorkerToggleOptions IngestorEVV { get; set; } = new();
        public WorkerToggleOptions RetryEVVProvAckRes { get; set; } = new();
        public WorkerToggleOptions IngestFIProvAckRes { get; set; } = new();
        public WorkerToggleOptions RetryFIProvAckRes { get; set; } = new();
        public WorkerToggleOptions Archiver { get; set; } = new();
        public WorkerToggleOptions Invoker { get; set; } = new();
        public WorkerToggleOptions RetryFolderProcessor { get; set; } = new();
    }

}

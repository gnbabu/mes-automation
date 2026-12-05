using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class WorkerOptions
    {
        public int BatchSize { get; init; } = 100;

        /// <summary>Seconds between polling cycles.</summary>
        public int PollIntervalSeconds { get; init; } = 10;

        /// <summary>Max concurrent operations (if you add parallelism later).</summary>
        public int MaxConcurrency { get; init; } = 8;

        /// <summary>Graceful shutdown wait time.</summary>
        public int ShutdownGraceSeconds { get; init; } = 30;


        /// <summary>
        /// Maximum number of messages processed concurrently per worker instance.
        /// </summary>
        public int MaxConcurrentMessages { get; set; } = 3;

        /// <summary>
        /// Maximum allowed working-set memory (in MB) before forcing a restart.
        /// </summary>
        public int MaxMemoryMb { get; set; } = 600;

        /// <summary>
        /// How often (in seconds) to check memory usage.
        /// </summary>
        public int MemoryCheckIntervalSeconds { get; set; } = 30;

        public int MaxDegreeOfParallelism { get; set; }

    }
}

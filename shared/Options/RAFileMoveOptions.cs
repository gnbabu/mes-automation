using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class RAFileMoveOptions
    {
        public string BaseArchivePath { get; init; } = string.Empty;
        public string BaseToProcessPath { get; init; } = string.Empty;
        public string BaseToExtractPath { get; init; } = string.Empty;
        public string BaseToUploadPath { get; init; } = string.Empty;
        public string BaseErrorPath { get; init; } = string.Empty;
        public string BaseResponseErrorXMLPath { get; init; } = string.Empty;
        public string BaseSuccessPath { get; init; } = string.Empty;
        public string SourceFolder { get; init; } = string.Empty;

        // File enumeration
        public string SearchPattern { get; init; } = "*.zip";
        public bool IncludeSubdirectories { get; init; } = false;

        // Processing controls
        public int BatchSize { get; init; } = 10_000;
        public int MaxDegreeOfParallelism { get; init; } = Math.Max(1, Environment.ProcessorCount);

        // Retry strategy
        public int RetryCount { get; init; } = 3;
        public int RetryDelayMs { get; init; } = 500;

        // Prefix → folder resolution
        public int FileNamePrefixLength { get; init; } = 7;
        public int PollIntervalSeconds { get; init; } = 30; // how long to wait when idle
        public bool ExitWhenIdle { get; init; } = false;    // set true for backfill jobs
        public int PollingIntervalSeconds { get; set; } = 30;
        public int MaxBackoffSeconds { get; set; } = 30;
        public int ChannelCapacity { get; set; } = 1000;
        public int OpenRetryCount { get; set; } = 5;
        public int OpenRetryDelayMs { get; set; } = 500;
        public int DedupeWindowSeconds { get; set; } = 5;
        public int DeleteRetryCount { get; set; } = 5;
        public int DeleteRetryDelayMs { get; set; } = 500;
        public int LeaseRetryCount { get; set; } = 5;
        public int LeaseRetryDelayMs { get; set; } = 500;
    }

}

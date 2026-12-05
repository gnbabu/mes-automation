using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Shared.Options
{
    public sealed class MQFolderOptions
    {
        [Required] public string BaseArchivePath { get; set; } = default!;
        [Required] public string BaseToProcessPath { get; set; } = default!;
        [Required] public string BaseErrorPath { get; set; } = default!;

        public string Filter { get; set; } = "*.json";
        public int PollingIntervalSeconds { get; set; } = 30;
        public int MaxBackoffSeconds { get; set; } = 30;
        public int ChannelCapacity { get; set; } = 1000;
        public int MaxDegreeOfParallelism { get; set; } = 4;
        public int OpenRetryCount { get; set; } = 5;
        public int OpenRetryDelayMs { get; set; } = 500;
        public int DedupeWindowSeconds { get; set; } = 5;
        public int DeleteRetryCount { get; set; } = 5;
        public int DeleteRetryDelayMs { get; set; } = 500;
        public int LeaseRetryCount { get; set; } = 5;
        public int LeaseRetryDelayMs { get; set; } = 500;

    }

}

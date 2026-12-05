using System;
using System.Collections.Generic;
using System.Text;

namespace Automation.TestSuite.Worker.Models
{
    public class TestSuiteSettings
    {
        public string InputLocation { get; set; }
            = string.Empty;

        public string ExtractionPath { get; set; }
            = string.Empty;

        public string BulkInputLocation { get; set; } 
            = string.Empty;

        public string BulkProcessingLocation { get; set; } = string.Empty;

        public string BulkCompletedLocation { get; set; } = string.Empty;

        public string BulkFailedLocation { get; set; } = string.Empty;

        public string ActivePath { get; set; }
            = string.Empty;

        public string ArchivePath { get; set; }
            = string.Empty;

        public int PollingIntervalSeconds { get; set; }
            = 30;
    }
}


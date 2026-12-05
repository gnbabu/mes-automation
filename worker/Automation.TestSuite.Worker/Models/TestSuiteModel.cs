using System;
using System.Collections.Generic;
using System.Text;

namespace Automation.TestSuite.Worker.Models
{
    public class TestSuiteModel
    {
        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; }
            = string.Empty;

        public string Version { get; set; }
            = string.Empty;

        public string FileName { get; set; }
            = string.Empty;
        public int DocumentId { get; set; }

        public string IncomingLocationPath { get; set; }
            = string.Empty;

        public string Sha256Hash { get; set; }
            = string.Empty;

        public string ReleaseNotes { get; set; }
            = string.Empty;

        public string Status { get; set; }
            = string.Empty;

        public bool IsExtracted { get; set; }

        public DateTime CreatedDateTime { get; set; }
    }
}


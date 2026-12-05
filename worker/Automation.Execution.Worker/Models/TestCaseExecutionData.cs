using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Execution.Worker.Models
{
    public class TestCaseExecutionData
    {
        public int TestCaseAssignmentId { get; set; }

        public int ReleaseId { get; set; }

        public int EnvironmentId { get; set; }

        public Guid? AssignedUserId { get; set; }

        public int TestCaseId { get; set; }

        public string TestCaseName { get; set; } =
            string.Empty;

        public string EntryClass { get; set; } =
            string.Empty;

        public string EntryMethod { get; set; } =
            string.Empty;

        public string? FlowName { get; set; }

        public int? EstimatedDurationSeconds { get; set; }

        public int TestSuiteId { get; set; }

        public string TestSuiteName { get; set; } =
            string.Empty;

        public string EntryAssembly { get; set; } =
            string.Empty;

        public string ActiveLocationPath { get; set; } =
            string.Empty;

        public string Version { get; set; } =
            string.Empty;
    }
}
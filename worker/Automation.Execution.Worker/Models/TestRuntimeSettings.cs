using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Execution.Worker.Models
{
    public class TestRuntimeSettings
    {
        public string SharedRuntimePath { get; set; } =
            @"C:\Automation\TestRuntime";

        public string ExecutionWorkingPath { get; set; } =
            @"C:\Automation\TestRuns";

        public int ExecutionTimeoutMinutes { get; set; } = 60;
    }
}
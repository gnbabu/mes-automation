using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Cleanup.Worker.Models
{
    public class CleanupRuleModel
    {
        public int CleanupRuleId { get; set; }

        public string RuleName { get; set; }
            = string.Empty;

        public string CleanupType { get; set; }
            = string.Empty;

        public string TargetPath { get; set; }
            = string.Empty;

        public int RetentionDays { get; set; }

        public int ScheduleFrequencyId { get; set; }

        public string FrequencyCode { get; set; }
            = string.Empty;

        public int FrequencyInterval { get; set; }

        public DateTime? LastRunDateTime { get; set; }

        public DateTime? NextRunDateTime { get; set; }

        public bool IsActive { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Cleanup.Worker.Models
{
    public class CleanupSettings
    {
        /// <summary>
        /// How often the worker wakes up and checks rules.
        /// </summary>
        public int PollingIntervalSeconds { get; set; }

        /// <summary>
        /// How often cleanup rules are refreshed from the database.
        /// </summary>
        public int CacheRefreshMinutes { get; set; } = 5;
    }
}

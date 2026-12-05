using Automation.Cleanup.Worker.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Cleanup.Worker.Interfaces
{
    public interface ICleanupRepository
    {
        Task<IEnumerable<CleanupRuleModel>>
            GetActiveRulesAsync();

        Task UpdateExecutionAsync(
            int cleanupRuleId,
            DateTime nextRunDateTime);
    }
}

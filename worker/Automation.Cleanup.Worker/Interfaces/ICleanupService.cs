using Automation.Cleanup.Worker.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Cleanup.Worker.Interfaces
{
    public interface ICleanupService
    {
        Task ExecuteRuleAsync(
            CleanupRuleModel rule,
            CancellationToken cancellationToken);
    }
}

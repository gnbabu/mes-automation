using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Notification.Worker.Interfaces
{
    public interface IWorkerLogRepository
    {
        Task LogAsync(
            string workerName,
            string logLevel,
            string message,
            string? exception = null,
            Guid? correlationId = null);
    }
}

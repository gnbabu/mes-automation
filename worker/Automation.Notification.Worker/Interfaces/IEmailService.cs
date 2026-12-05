using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Notification.Worker.Interfaces
{
    public interface IEmailService
    {
        Task SendAsync(
            string recipientEmail,
            string subject,
            string body);
    }
}

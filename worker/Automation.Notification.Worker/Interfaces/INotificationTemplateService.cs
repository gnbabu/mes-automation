using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Notification.Worker.Interfaces
{
    public interface INotificationTemplateService
    {
        Task<string> RenderSubjectAsync(
            string templateName,
            Dictionary<string, string> data);

        Task<string> RenderBodyAsync(
            string templateName,
            Dictionary<string, string> data);
    }
}

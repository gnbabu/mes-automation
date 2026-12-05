using Automation.Execution.Worker.Models;

namespace Automation.Execution.Worker.Interfaces
{
    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string body);
        Task SendAsync(EmailMessage message);
    }
}

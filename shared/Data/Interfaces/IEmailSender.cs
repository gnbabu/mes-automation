using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Interfaces
{
    public interface IEmailSender
    {
        Task SendAsync(
            string htmlBody,
            string to,
            string subject,
            CancellationToken ct);
    }
}

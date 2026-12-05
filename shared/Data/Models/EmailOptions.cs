using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Data.Models
{
    public sealed class EmailOptions
    {
        public string SmtpHost { get; init; } = string.Empty;
        public int SmtpPort { get; init; } = 25;
        public bool EnableSsl { get; init; } = false;

        public string FromAddress { get; init; } = string.Empty;
        public string FromDisplayName { get; init; } = string.Empty;
        public string TemplatePath { get; init; } = string.Empty;
        public string PdmsUrl { get; init; } = string.Empty;

        // Legacy-compatible defaults
        public bool UseDefaultCredentials { get; init; } = true;

        // Optional SMTP auth
        public string? Username { get; init; }
        public string? Password { get; init; }

        public bool DisableEmailSend { get; init; } = true;

    }

}

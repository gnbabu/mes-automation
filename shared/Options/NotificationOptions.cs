using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class NotificationOptions
    {
        public string TemplatePath { get; init; } = string.Empty;
        public string FromAddress { get; init; } = string.Empty;
        public string PdmsEmail { get; init; } = string.Empty;
        public string PdmsUrl { get; init; } = string.Empty;
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public enum SubfolderStrategy { None, Date, MessageId, Tenant }
    public sealed class QueueMessageStorageOptions
    {
        public string BasePath { get; init; } = string.Empty;
        public SubfolderStrategy SubfolderStrategy { get; init; } = SubfolderStrategy.Date;
        public bool CreateDateTreeOnStartup { get; init; } = true;
        public int RetentionDays { get; init; } = 30;
    }

}

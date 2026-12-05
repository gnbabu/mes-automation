using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class AppConfigOptions
    {
        public TimeSpan CronCacheDuration { get; set; } = TimeSpan.FromMinutes(30);
    }
}

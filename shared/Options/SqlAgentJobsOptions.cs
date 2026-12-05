using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class SqlAgentJobsOptions
    {
        public string ProviderRplGenerator { get; set; } = string.Empty;
        public string BulkProviderDataGenerator { get; set; } = string.Empty;
        public string SourceDatabaseName { get; set; } = string.Empty;
    }
}

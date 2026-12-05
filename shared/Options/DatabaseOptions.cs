using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public sealed class DatabaseOptions
    {
        public string? DefaultConnectionName { get; set; } = string.Empty;

        public string? ConnectionString { get; set; } = string.Empty;

        public int CommandTimeoutSeconds { get; set; } = 30;

        public bool EnableMars { get; set; } = false;

        /// <summary>
        /// Named connection strings (e.g., "primary", "reporting", "analytics").
        /// </summary>
        public Dictionary<string, string>? Connections { get; set; } = new();
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Options
{
    public enum RollingInterval { None, Day }
    public sealed class FileLoggerOptions
    {
        public string BasePath { get; set; } = DefaultBasePath();
        public string FileName { get; set; } = "worker.log";
        public RollingInterval RollingInterval { get; set; } = RollingInterval.Day;
        public int? MaxFileSizeMB { get; set; } = 50; // null = unlimited
        public int RetentionDays { get; set; } = 30;
        public bool IncludeScopes { get; set; } = true;

        // Example: "{Timestamp:O} [{Level}] {worker_name} {message_id} {Message}{NewLine}{Exception}"
        public string OutputTemplate { get; set; } =
            "{Timestamp:O} [{Level}] {worker_name} {message_id} {Message}{NewLine}{Exception}";

        public static string DefaultBasePath()
        {
            // Cross-platform default
            var programData = Environment.GetEnvironmentVariable("PROGRAMDATA");
            if (!string.IsNullOrEmpty(programData))
                return System.IO.Path.Combine(programData, "SI", "MQ", "logs");

            return "/var/log/si-mq";
        }
    }

}

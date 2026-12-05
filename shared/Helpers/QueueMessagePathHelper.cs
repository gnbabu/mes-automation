using Shared.Data.Models;
using Shared.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Shared.Helpers
{

    public static class QueueMessagePathHelper
    {
        public static string ComputeIncomingQueueDateFolder(
            string queueName,
            MQFolderOptions cfg,
            DateTime? clockUtc = null)
        {
            if (cfg is null) throw new ArgumentNullException(nameof(cfg));
            if (string.IsNullOrWhiteSpace(cfg.BaseArchivePath))
                throw new ArgumentException("BasePath must be configured.", nameof(cfg));
            if (string.IsNullOrWhiteSpace(queueName))
                throw new ArgumentException("Queue name must be provided.", nameof(queueName));

            var now = clockUtc ?? DateTime.UtcNow;
            var year = now.Year.ToString(CultureInfo.InvariantCulture);
            var month = now.Month.ToString("00", CultureInfo.InvariantCulture);
            var day = now.Day.ToString("00", CultureInfo.InvariantCulture);

            return Path.Combine(cfg.BaseArchivePath, queueName, year, month, day);
        }

        public static string ComputeIncomingQueueDateFolder(
            string queueName,
            RAFileMoveOptions cfg,
            DateTime? clockUtc = null)
        {
            if (cfg is null) throw new ArgumentNullException(nameof(cfg));
            if (string.IsNullOrWhiteSpace(cfg.BaseArchivePath))
                throw new ArgumentException("BasePath must be configured.", nameof(cfg));
            if (string.IsNullOrWhiteSpace(queueName))
                throw new ArgumentException("Queue name must be provided.", nameof(queueName));

            var now = clockUtc ?? DateTime.UtcNow;
            var year = now.Year.ToString(CultureInfo.InvariantCulture);
            var month = now.Month.ToString("00", CultureInfo.InvariantCulture);
            var day = now.Day.ToString("00", CultureInfo.InvariantCulture);

            return Path.Combine(cfg.BaseArchivePath, queueName, year, month, day);
        }

        /// <summary>
        /// Computes a file path using: {BasePath}/{QueueName}/{yyyyMMdd}/payload.json
        /// Does not create directories; returns the path string only.
        /// </summary>
        public static string ComputeMessageFilePath(
            string queueName,
            QueueMessageStorageOptions cfg,
            string fileName,
            DateTime? clockUtc = null)
        {
            if (cfg is null) throw new ArgumentNullException(nameof(cfg));
            if (string.IsNullOrWhiteSpace(cfg.BasePath))
                throw new ArgumentException("BasePath must be configured.", nameof(cfg));

            if (string.IsNullOrWhiteSpace(queueName))
                throw new ArgumentException("Queue name must be provided.", nameof(queueName));

            var now = clockUtc ?? DateTime.UtcNow;
            var ymd = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

            var dir = Path.Combine(cfg.BasePath, queueName, ymd);
            return Path.Combine(dir, "payload.json");

        }

        // Helper used by the original folder method
        private static string BuildDatePathWithLeaf(string basePath, DateTime utc, string? messageId)
        {
            var year = utc.Year.ToString(CultureInfo.InvariantCulture);
            var month = utc.Month.ToString("00", CultureInfo.InvariantCulture);
            var day = utc.Day.ToString("00", CultureInfo.InvariantCulture);
            var idLeaf = EnsureId(messageId);

            return Path.Combine(basePath, year, month, day, idLeaf);
        }

        private static string EnsureId(string? id) =>
            string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id.Trim();
    }


}

using Shared.Options;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Shared.Helpers
{
    public static class MQFolderPathHelper
    {
        public static (string archive, string toProcess, string error) ResolveForQueue(
            MQFolderOptions opt, string queueName)
        {
            DateTime? clockUtc = null;
            var now = clockUtc ?? DateTime.UtcNow;
            //var year = now.Year.ToString(CultureInfo.InvariantCulture);
            //var month = now.Month.ToString("00", CultureInfo.InvariantCulture);
            //var day = now.Day.ToString("00", CultureInfo.InvariantCulture);

            var archive = Path.Combine(opt.BaseArchivePath, queueName); 
            //var toProcess = Path.Combine(opt.BaseToProcessPath, queueName, year, month, day);
            var toProcess = Path.Combine(opt.BaseToProcessPath, queueName);
            var error = Path.Combine(opt.BaseErrorPath, queueName);
            return (archive, toProcess, error);
        }
        public static string ResolveForToProcessQueue(MQFolderOptions opt, string queueName)
        {
            var toProcess = Path.Combine(opt.BaseToProcessPath, queueName);
            return toProcess;
        }
    }
}

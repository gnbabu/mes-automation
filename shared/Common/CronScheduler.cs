using CON = Shared.Data.Constants;
using Cronos;

namespace Shared.Common
{
    public class CronScheduler
    {
        private readonly string _cronExp;
        private readonly CronExpression _cron;
        private readonly TimeZoneInfo _timeZone;

        public CronScheduler(string cronExp, bool hasSeconds, string timeZoneId = CON.AppConstants.AppConfigs.CronosTimeZone)
        {
            if (string.IsNullOrWhiteSpace(cronExp))
                throw new ArgumentException("cronExp is null/empty", nameof(cronExp));

            // Choose the correct format based on your data.
            _cron = CronExpression.Parse(
                cronExp,
                hasSeconds ? CronFormat.IncludeSeconds : CronFormat.Standard
            );

            // Use a consistent time zone for execution expectations (DST-aware).
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            _cronExp = cronExp;
        }

        public async Task RunAsync(Func<CancellationToken, Task> job, CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _timeZone);

                var next = _cron.GetNextOccurrence(now, _timeZone);
                if (next == null)
                {
                    // No more occurrences (e.g., limited range expressions).
                    break;
                }

                var delay = next.Value - now;
                if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }

                // Execute the job (always check cancellation inside job).
                try
                {
                    await job(stoppingToken);
                }
                catch (Exception ex)
                {
                    // Log and continue loop
                    Console.Error.WriteLine($"[{DateTimeOffset.UtcNow:u}] Job error: {ex}");
                }
            }
        }
    }
}



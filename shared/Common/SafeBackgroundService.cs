using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Shared.Common
{
    /// <summary>
    /// Base class that prevents unhandled BackgroundService exceptions
    /// from crashing the host. Provides retry with backoff and
    /// controlled fatal escalation.
    /// </summary>
    public abstract class SafeBackgroundService : BackgroundService
    {
        private readonly ILogger _logger;

        protected SafeBackgroundService(ILogger logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Framework entry point. Sealed to guarantee safety behavior.
        /// </summary>
        protected sealed override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var attempt = 0;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    attempt++;

                    _logger.LogInformation(
                        "{Service} starting (attempt {Attempt})",
                        GetType().Name,
                        attempt);

                    await ExecuteAsyncSafe(stoppingToken);

                    // If the worker returns normally, reset attempts
                    attempt = 0;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Normal service shutdown
                    _logger.LogInformation(
                        "{Service} stopping gracefully",
                        GetType().Name);
                    break;
                }
                catch (FatalServiceException)
                {
                    // Explicit fatal escalation
                    _logger.LogCritical(
                        "{Service} encountered a fatal error – terminating process",
                        GetType().Name);
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "{Service} failed (attempt {Attempt})",
                        GetType().Name,
                        attempt);

                    if (attempt >= MaxRestartAttempts)
                    {
                        _logger.LogCritical(
                            "{Service} exceeded max restart attempts – escalating to fatal",
                            GetType().Name);
                        throw;
                    }

                    var delay = CalculateBackoff(attempt);

                    _logger.LogWarning(
                        "{Service} restarting in {DelaySeconds}s",
                        GetType().Name,
                        delay.TotalSeconds);

                    await Task.Delay(delay, stoppingToken);
                }
            }
        }

        /// <summary>
        /// Worker-specific logic goes here.
        /// Exceptions thrown from this method are handled safely.
        /// </summary>
        protected abstract Task ExecuteAsyncSafe(CancellationToken stoppingToken);

        /// <summary>
        /// Maximum restart attempts before escalating to fatal.
        /// </summary>
        protected virtual int MaxRestartAttempts => 5;

        private static TimeSpan CalculateBackoff(int attempt)
        {
            var baseDelaySeconds = Math.Min(Math.Pow(2, attempt), 60);
            var jitter = Random.Shared.NextDouble() * 0.3 + 0.85; // 85–115%
            return TimeSpan.FromSeconds(baseDelaySeconds * jitter);
        }
    }
}
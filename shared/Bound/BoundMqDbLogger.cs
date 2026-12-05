using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Shared.Data.Interfaces;
using Shared.Data.Models;
using CON = Shared.Data.Constants;

namespace Shared.Bound
{

    /// <summary>
    /// Buffered, non-blocking DB logger for MQ worker logs.
    /// - Writes are fire-and-forget; if the channel is full, entries are dropped (to protect the worker).
    /// - DB failures are swallowed (best-effort logging).
    /// </summary>
    public sealed class BoundMqDbLogger : IAsyncDisposable
    {
        private readonly IAppDbLogger _repo;
        private readonly Channel<MqLogEntry> _channel;
        private readonly CancellationTokenSource _cts = new();
        private readonly Task _pump;

        private readonly Guid _threadId;
        private readonly Guid _createdBy;

        public BoundMqDbLogger(IAppDbLogger repo, Guid threadId, Guid createdBy, int capacity = 1024)
        {
            _repo = repo;
            _threadId = threadId;
            _createdBy = createdBy;

            _channel = Channel.CreateBounded<MqLogEntry>(new BoundedChannelOptions(capacity)
            {
                SingleReader = true,
                SingleWriter = false,
                // Protect the hot path: if overwhelmed, drop newest logs
                FullMode = BoundedChannelFullMode.DropWrite
            });

            _pump = Task.Run(() => DrainAsync(_cts.Token));
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                _channel.Writer.TryComplete();
                _cts.Cancel();
            }
            catch
            {
                // ignore
            }

            try
            {
                await _pump.ConfigureAwait(false);
            }
            catch
            {
                // ignore (best-effort)
            }
            finally
            {
                _cts.Dispose();
            }
        }

        public void Info(string message, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null)
            => Enqueue(CON.DbConstants.ErrorType.Information, message, caller);

        public void Warning(string message, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null)
            => Enqueue(CON.DbConstants.ErrorType.Warning, message, caller);

        public void Error(string message, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null)
            => Enqueue(CON.DbConstants.ErrorType.Error, message, caller);

        public void Log(string priority, string message, [System.Runtime.CompilerServices.CallerMemberName] string? caller = null)
            => Enqueue(priority, message, caller);

        private void Enqueue(string priority, string message, string? caller)
        {
            // Never block; if channel is full or writer completed, TryWrite may fail (we ignore it).
            _channel.Writer.TryWrite(new MqLogEntry
            {
                ThreadId = _threadId,
                CreatedBy = _createdBy,
                Priority = priority,
                Message = message,
                ProcessName = caller ?? "Unknown"
            });
        }

        private static bool Is(string? value, string expected) =>
            string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);

        private async Task DrainAsync(CancellationToken token)
        {
            try
            {
                while (await _channel.Reader.WaitToReadAsync(token).ConfigureAwait(false))
                {
                    while (_channel.Reader.TryRead(out var entry))
                    {
                        try
                        {
                            // Normalize comparisons via static string.Equals to avoid instance/static confusion.
                            if (Is(entry.Priority, CON.DbConstants.ErrorType.Error) || Is(entry.Priority, "ERROR"))
                            {
                                await _repo.LogMQWorkerDBErrorAsync(
                                        entry.ThreadId, entry.Message, entry.CreatedBy, token, entry.ProcessName)
                                    .ConfigureAwait(false);
                            }
                            else if (Is(entry.Priority, CON.DbConstants.ErrorType.Warning) || Is(entry.Priority, "WARN"))
                            {
                                await _repo.LogMQWorkerDBWarningAsync(
                                        entry.ThreadId, entry.Message, entry.CreatedBy, token, entry.ProcessName)
                                    .ConfigureAwait(false);
                            }
                            else if (Is(entry.Priority, CON.DbConstants.ErrorType.Information) || Is(entry.Priority, "INFO"))
                            {
                                await _repo.LogMQWorkerDBInfoAsync(
                                        entry.ThreadId, entry.Message, entry.CreatedBy, token, entry.ProcessName)
                                    .ConfigureAwait(false);
                            }
                            else
                            {
                                await _repo.LogMQWorkerDBAsync(
                                        entry.ThreadId, entry.Message, entry.Priority, entry.CreatedBy, token, entry.ProcessName)
                                    .ConfigureAwait(false);
                            }
                        }
                        catch
                        {
                            // Swallow: DB down/proc error.
                            // Small delay to avoid tight spin if DB is persistently failing.
                            try { await Task.Delay(250, token).ConfigureAwait(false); } catch { /* ignore */ }
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // normal shutdown
            }
            catch
            {
                // Last-resort swallow; the pump should never crash the process.
            }
        }
    }
}
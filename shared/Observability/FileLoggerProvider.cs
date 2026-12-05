using Microsoft.Extensions.Logging;
using Shared.Options;
using System.Globalization;
using System.Text;

namespace Shared.Observability
{
    public sealed class FileLoggerProvider : ILoggerProvider, ISupportExternalScope
    {
        private readonly FileLoggerOptions _options;
        private IExternalScopeProvider? _scopeProvider;

        private readonly object _lock = new();
        private string _currentPath = string.Empty;
        private FileStream? _stream;
        private StreamWriter? _writer;

        public FileLoggerProvider(FileLoggerOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            Directory.CreateDirectory(_options.BasePath);
            ApplyRetentionPolicy();
        }

        public ILogger CreateLogger(string categoryName)
            => new FileLogger(this, _scopeProvider, categoryName);

        public void SetScopeProvider(IExternalScopeProvider scopeProvider)
            => _scopeProvider = scopeProvider;

        internal void WriteLine(string line)
        {
            var now = DateTime.Now;

            lock (_lock)
            {
                RotateIfNeeded(now);
                _writer!.WriteLine(line);
                _writer.Flush();
            }
        }

        private void RotateIfNeeded(DateTime now)
        {
            var datePart = _options.RollingInterval == RollingInterval.Day
                ? now.ToString("yyyyMMdd")
                : "current";

            var fileName = Path.GetFileNameWithoutExtension(_options.FileName);
            var ext = Path.GetExtension(_options.FileName);
            if (string.IsNullOrEmpty(ext)) ext = ".log";

            var path = Path.Combine(
                _options.BasePath,
                $"{fileName}-{datePart}{ext}"
            );

            if (_currentPath == path && _stream != null)
                return;

            CloseWriter();

            _stream = new FileStream(
                path,
                FileMode.Append,
                FileAccess.Write,
                FileShare.ReadWrite | FileShare.Delete
            );

            _writer = new StreamWriter(
                _stream,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
            );

            _currentPath = path;
        }

        private void CloseWriter()
        {
            try { _writer?.Flush(); } catch { }
            try { _writer?.Dispose(); } catch { }
            try { _stream?.Dispose(); } catch { }

            _writer = null;
            _stream = null;
        }

        private void ApplyRetentionPolicy()
        {
            if (_options.RetentionDays <= 0) return;

            foreach (var file in Directory.GetFiles(_options.BasePath, "*.log"))
            {
                var info = new FileInfo(file);
                if (info.LastWriteTime < DateTime.Now.AddDays(-_options.RetentionDays))
                {
                    try { File.Delete(file); } catch { }
                }
            }
        }

        public void Dispose()
        {
            CloseWriter();
        }
    }

    internal sealed class FileLogger : ILogger
    {
        private readonly FileLoggerProvider _provider;
        private IExternalScopeProvider? _scopeProvider;
        private readonly string _category;

        public FileLogger(
            FileLoggerProvider provider,
            IExternalScopeProvider? scopeProvider,
            string category)
        {
            _provider = provider;
            _scopeProvider = scopeProvider;
            _category = category;
        }

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public IDisposable BeginScope<TState>(TState state)
            => _scopeProvider?.Push(state) ?? new NoopScope();

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var now = DateTime.Now;
            var message = formatter(state, exception);

            var line = RenderLine(now, logLevel, _category, message, exception);
            _provider.WriteLine(line);
        }

        private string RenderLine(
            DateTime ts,
            LogLevel level,
            string category,
            string message,
            Exception? exception)
        {
            var sb = new StringBuilder(256);

            sb.Append(ts.ToString("O", CultureInfo.InvariantCulture))
              .Append(' ')
              .Append('[').Append(level).Append(']').Append(' ')
              .Append("cat=").Append(category).Append(' ')
              .Append(message);

            if (exception != null)
            {
                sb.Append(" | EX: ")
                  .Append(exception.GetType().Name)
                  .Append(": ")
                  .Append(exception.Message);

                if (exception.StackTrace != null)
                {
                    sb.AppendLine();
                    sb.Append(exception.StackTrace);
                }
            }

            return sb.ToString();
        }

        private sealed class NoopScope : IDisposable
        {
            public void Dispose() { }
        }
    }
}
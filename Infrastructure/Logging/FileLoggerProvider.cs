using Microsoft.Extensions.Logging;
using System.IO;

namespace Embarch.Infrastructure.Logging
{
    /// <summary>
    /// Simple file-based logger provider and logger implementation.
    /// Writes log lines to a single file with a lock to ensure thread-safety.
    /// This is intentionally minimal; replace with a robust rolling logger for production.
    /// </summary>
    public class FileLoggerProvider : ILoggerProvider
    {
        private readonly StreamWriter _writer;
        private readonly object _sync = new object();
        private bool _disposed;

        public FileLoggerProvider(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            var dir = Path.GetDirectoryName(filePath);
            if (string.IsNullOrEmpty(dir))
                dir = AppContext.BaseDirectory;

            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            // Use explicit FileStream creation to ensure proper cleanup
            var stream = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.Read);
            _writer = new StreamWriter(stream) { AutoFlush = true };
        }

        public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

        internal void WriteLine(string line)
        {
            lock (_sync)
            {
                // Check if disposed to avoid writing to a disposed stream
                if (_disposed)
                    return; // Silently ignore writes after disposal (logging should never throw)

                _writer.WriteLine(line);
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            lock (_sync)
            {
                if (_disposed)
                    return;

                if (disposing)
                {
                    // Dispose managed resources
                    _writer.Dispose(); // This also disposes the underlying FileStream
                }

                _disposed = true;
            }
        }
    }

    internal class FileLogger : ILogger
    {
        private readonly FileLoggerProvider _provider;
        private readonly string _category;

        public FileLogger(FileLoggerProvider provider, string category)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _category = category ?? throw new ArgumentNullException(nameof(category));
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;
        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            if (formatter == null) return;

            try
            {
                var message = formatter(state, exception);
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                var line = $"{timestamp} [{logLevel}] {_category}: {message}";
                if (exception != null)
                    line += Environment.NewLine + exception.ToString();

                _provider.WriteLine(line);
            }
            catch
            {
                // Logging must never throw
            }
        }
    }

    internal sealed class NullScope : IDisposable
    {
        public static NullScope Instance { get; } = new NullScope();
        private NullScope() { } // Private constructor to enforce singleton
        public void Dispose() { }
    }
}

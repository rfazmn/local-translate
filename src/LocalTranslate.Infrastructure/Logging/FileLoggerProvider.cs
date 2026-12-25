using System.Globalization;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Logging;

public sealed class FileLoggerProvider(string folder) : ILoggerProvider
{
    private const long MaxFileSize = 1 << 20;
    private readonly Lock _lock = new();
    private readonly string _path = Path.Combine(folder, "app.log");

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName[(categoryName.LastIndexOf('.') + 1)..]);

    public void Dispose()
    {
    }

    private void Write(string line)
    {
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(folder);
                if (File.Exists(_path) && new FileInfo(_path).Length > MaxFileSize)
                {
                    File.Move(_path, Path.Combine(folder, "app.old.log"), overwrite: true);
                }

                File.AppendAllText(_path, line);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
            var details = exception is null ? "" : Environment.NewLine + exception;
            provider.Write($"{time} {logLevel,-11} {category}: {formatter(state, exception)}{details}{Environment.NewLine}");
        }
    }
}

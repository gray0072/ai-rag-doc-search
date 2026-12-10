using Microsoft.Extensions.Logging;

namespace DocSearch.Lab.Ai;

/// <summary>
/// Writes log lines of AI calls (cache hits, tokens, retries) to a writer: stderr in the lab, so stdout keeps only the
/// command's result; a <see cref="StringWriter"/> in tests.
/// </summary>
public sealed class TextWriterLoggerProvider(TextWriter writer, LogLevel minimumLevel) : ILoggerProvider
{
    private readonly Lock _lock = new();
    private readonly TextWriter _writer = writer;
    private readonly LogLevel _minimumLevel = minimumLevel;

    public ILogger CreateLogger(string categoryName) => new Logger(this);

    public void Dispose()
    {
    }

    private sealed class Logger(TextWriterLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= provider._minimumLevel && logLevel != LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var level = logLevel switch
            {
                LogLevel.Warning => "warn",
                LogLevel.Error or LogLevel.Critical => "fail",
                LogLevel.Information => "info",
                _ => "dbug",
            };

            lock (provider._lock)
            {
                provider._writer.WriteLine($"{level}: {formatter(state, exception)}");
            }
        }
    }
}

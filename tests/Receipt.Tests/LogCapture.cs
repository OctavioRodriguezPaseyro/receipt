using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace Receipt.Tests;

public sealed class LogCapture : ILoggerProvider
{
    private readonly ConcurrentBag<LogRecord> _records = [];

    public ILogger CreateLogger(string categoryName) => new CaptureLogger(categoryName, _records);

    public IReadOnlyCollection<LogRecord> Records => _records;

    public void Dispose() { }

    public void Clear() => _records.Clear();

    private sealed class CaptureLogger(string categoryName, ConcurrentBag<LogRecord> records)
        : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            var structuredState = state as IReadOnlyList<KeyValuePair<string, object?>>;
            records.Add(
                new LogRecord(
                    logLevel,
                    formatter(state, exception),
                    categoryName,
                    structuredState is null ? [] : structuredState.ToArray()
                )
            );
        }
    }
}

public sealed record LogRecord(
    LogLevel Level,
    string Message,
    string Category,
    IReadOnlyList<KeyValuePair<string, object?>> State
);

using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Sasd.FinanceControl.Infrastructure.Logging;

/// <summary>
/// Writes structured application log events as one JSON object per line.
/// </summary>
/// <remarks>
/// This intentionally small provider keeps Milestone 1 independent from a
/// third-party logging framework while still exposing the standard
/// <see cref="ILogger"/> abstraction to the application. It can later be
/// replaced by Serilog or another provider without changing callers.
/// </remarks>
public sealed class JsonFileLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private readonly object _writeLock = new();
    private readonly string _logDirectory;
    private readonly LogLevel _minimumLevel;
    private readonly Encoding _encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    private IExternalScopeProvider _scopeProvider = new LoggerExternalScopeProvider();
    private bool _disposed;

    /// <summary>
    /// Initializes a file logger provider.
    /// </summary>
    /// <param name="logDirectory">Directory in which daily JSONL files are stored.</param>
    /// <param name="minimumLevel">Lowest level that should be persisted.</param>
    public JsonFileLoggerProvider(string logDirectory, LogLevel minimumLevel)
    {
        if (string.IsNullOrWhiteSpace(logDirectory))
        {
            throw new ArgumentException("A log directory is required.", nameof(logDirectory));
        }

        _logDirectory = Path.GetFullPath(logDirectory);
        _minimumLevel = minimumLevel;
        Directory.CreateDirectory(_logDirectory);
    }

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(GetType().FullName);
        }
        return new JsonFileLogger(this, categoryName, _minimumLevel, _scopeProvider);
    }

    /// <inheritdoc />
    public void SetScopeProvider(IExternalScopeProvider scopeProvider)
    {
        ArgumentNullException.ThrowIfNull(scopeProvider);
        _scopeProvider = scopeProvider;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Persists a fully normalized log event.
    /// </summary>
    /// <param name="entry">Serializable event data.</param>
    internal void Write(IReadOnlyDictionary<string, object?> entry)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(GetType().FullName);
        }

        var timestamp = entry.TryGetValue("timestampUtc", out var value) && value is DateTimeOffset dto
            ? dto
            : DateTimeOffset.UtcNow;

        var fileName = $"finance-control-{timestamp:yyyyMMdd}.jsonl";
        var filePath = Path.Combine(_logDirectory, fileName);
        var json = JsonSerializer.Serialize(entry);

        // Multiple logger instances can write concurrently. A process-local
        // lock keeps individual JSON lines intact. Cross-process coordination
        // is unnecessary because the desktop app is single-instance by default.
        lock (_writeLock)
        {
            File.AppendAllText(filePath, json + Environment.NewLine, _encoding);
        }
    }
}

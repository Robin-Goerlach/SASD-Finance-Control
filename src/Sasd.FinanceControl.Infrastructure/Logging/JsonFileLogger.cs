using Microsoft.Extensions.Logging;

namespace Sasd.FinanceControl.Infrastructure.Logging;

/// <summary>
/// Converts <see cref="ILogger"/> calls into structured JSONL records.
/// </summary>
internal sealed class JsonFileLogger : ILogger
{
    private readonly JsonFileLoggerProvider _provider;
    private readonly string _categoryName;
    private readonly LogLevel _minimumLevel;
    private readonly IExternalScopeProvider _scopeProvider;

    public JsonFileLogger(
        JsonFileLoggerProvider provider,
        string categoryName,
        LogLevel minimumLevel,
        IExternalScopeProvider scopeProvider)
    {
        _provider = provider;
        _categoryName = categoryName;
        _minimumLevel = minimumLevel;
        _scopeProvider = scopeProvider;
    }

    /// <inheritdoc />
    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        return _scopeProvider.Push(state);
    }

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel != LogLevel.None && logLevel >= _minimumLevel;
    }

    /// <inheritdoc />
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(formatter);

        var properties = ExtractStructuredProperties(state);
        var scopes = new List<string>();

        _scopeProvider.ForEachScope(
            static (scope, list) => list.Add(scope?.ToString() ?? string.Empty),
            scopes);

        var entry = new Dictionary<string, object?>
        {
            ["timestampUtc"] = DateTimeOffset.UtcNow,
            ["level"] = logLevel.ToString(),
            ["category"] = _categoryName,
            ["eventId"] = eventId.Id,
            ["eventName"] = eventId.Name,
            ["message"] = formatter(state, exception),
            ["exception"] = exception?.ToString(),
            ["properties"] = properties.Count == 0 ? null : properties,
            ["scopes"] = scopes.Count == 0 ? null : scopes,
        };

        _provider.Write(entry);
    }

    private static Dictionary<string, object?> ExtractStructuredProperties<TState>(TState state)
    {
        var properties = new Dictionary<string, object?>(StringComparer.Ordinal);

        if (state is not IEnumerable<KeyValuePair<string, object?>> values)
        {
            return properties;
        }

        foreach (var pair in values)
        {
            // {OriginalFormat} is the logging template supplied by ILogger.
            // Keeping it makes the raw event reviewable even when values vary.
            properties[pair.Key] = MakeJsonSafe(pair.Value);
        }

        return properties;
    }

    private static object? MakeJsonSafe(object? value)
    {
        return value switch
        {
            null => null,
            string or bool or byte or sbyte or short or ushort or int or uint or long or ulong
                or float or double or decimal or DateTime or DateTimeOffset or Guid => value,
            Enum enumValue => enumValue.ToString(),
            _ => value.ToString(),
        };
    }
}

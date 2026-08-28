namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Coordinates replaceable asynchronous UI requests so that only the most
/// recently started request is allowed to update the user interface.
/// </summary>
/// <remarks>
/// WinForms events such as <c>SelectionChanged</c>, filter changes and search
/// requests can start overlapping asynchronous operations. Without an explicit
/// gate, an older and slower request may finish after a newer one and overwrite
/// the newer UI state. <see cref="AsyncRequestGate"/> gives every request a
/// monotonically increasing generation and cancels the previously active
/// request. Callers must still verify <see cref="IsCurrent(long)"/> immediately
/// before applying a result to controls.
/// </remarks>
public sealed class AsyncRequestGate : IDisposable
{
    private readonly object _sync = new();
    private CancellationTokenSource? _currentSource;
    private long _generation;
    private bool _disposed;

    /// <summary>
    /// Starts a new request, invalidates the previous generation and cancels
    /// the previous request token.
    /// </summary>
    /// <param name="lifetimeToken">
    /// Optional lifetime token, normally the owning view's cancellation token.
    /// </param>
    /// <returns>A generation/token pair for the new request.</returns>
    public AsyncRequest Begin(CancellationToken lifetimeToken = default)
    {
        CancellationTokenSource? previousSource;
        AsyncRequest request;

        lock (_sync)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(AsyncRequestGate));
            }

            var currentSource = lifetimeToken.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(lifetimeToken)
                : new CancellationTokenSource();

            previousSource = _currentSource;
            _currentSource = currentSource;
            _generation++;
            request = new AsyncRequest(_generation, currentSource.Token);
        }

        CancelAndDispose(previousSource);
        return request;
    }

    /// <summary>
    /// Returns whether a request generation is still the newest active request.
    /// </summary>
    public bool IsCurrent(long generation)
    {
        lock (_sync)
        {
            return !_disposed
                && _currentSource is not null
                && generation == _generation;
        }
    }

    /// <summary>
    /// Invalidates and cancels the currently active request, if any.
    /// </summary>
    public void CancelCurrent()
    {
        CancellationTokenSource? source;

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _generation++;
            source = _currentSource;
            _currentSource = null;
        }

        CancelAndDispose(source);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CancellationTokenSource? source;

        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _generation++;
            source = _currentSource;
            _currentSource = null;
        }

        CancelAndDispose(source);
    }

    private static void CancelAndDispose(CancellationTokenSource? source)
    {
        if (source is null)
        {
            return;
        }

        try
        {
            source.Cancel();
        }
        finally
        {
            source.Dispose();
        }
    }
}

/// <summary>
/// Identifies one asynchronous request managed by <see cref="AsyncRequestGate"/>.
/// </summary>
/// <param name="Generation">Monotonically increasing request generation.</param>
/// <param name="CancellationToken">Token cancelled when the request becomes stale.</param>
public readonly record struct AsyncRequest(long Generation, CancellationToken CancellationToken);

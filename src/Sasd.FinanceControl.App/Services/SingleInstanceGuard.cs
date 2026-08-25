namespace Sasd.FinanceControl.App.Services;

/// <summary>
/// Prevents multiple instances from writing to the same local application data
/// at the same time.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private readonly Mutex _mutex;
    private bool _ownsMutex;
    private bool _disposed;

    /// <summary>
    /// Initializes the guard with a stable per-session mutex name.
    /// </summary>
    /// <param name="mutexName">Windows named-mutex identifier.</param>
    public SingleInstanceGuard(string mutexName)
    {
        if (string.IsNullOrWhiteSpace(mutexName))
        {
            throw new ArgumentException("A mutex name is required.", nameof(mutexName));
        }

        _mutex = new Mutex(initiallyOwned: false, mutexName);
    }

    /// <summary>
    /// Attempts to acquire exclusive ownership without blocking.
    /// </summary>
    /// <returns><see langword="true"/> when this process owns the mutex.</returns>
    public bool TryAcquire()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(GetType().FullName);
        }

        if (_ownsMutex)
        {
            return true;
        }

        try
        {
            _ownsMutex = _mutex.WaitOne(millisecondsTimeout: 0, exitContext: false);
        }
        catch (AbandonedMutexException)
        {
            // A previous process terminated without releasing the mutex. Windows
            // grants ownership to us in this case, so startup can safely proceed.
            _ownsMutex = true;
        }

        return _ownsMutex;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_ownsMutex)
        {
            _mutex.ReleaseMutex();
            _ownsMutex = false;
        }

        _mutex.Dispose();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

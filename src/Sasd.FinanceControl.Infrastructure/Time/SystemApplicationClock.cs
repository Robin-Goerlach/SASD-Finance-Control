using Sasd.FinanceControl.Application.Time;

namespace Sasd.FinanceControl.Infrastructure.Time;

/// <summary>
/// Production clock backed by the operating system's UTC clock.
/// </summary>
public sealed class SystemApplicationClock : IApplicationClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

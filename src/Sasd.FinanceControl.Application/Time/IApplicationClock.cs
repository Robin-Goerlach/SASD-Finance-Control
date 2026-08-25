namespace Sasd.FinanceControl.Application.Time;

/// <summary>
/// Provides the current time to application services.
/// </summary>
/// <remarks>
/// Time-sensitive finance rules such as due dates, contract terms and monthly
/// checks should not call <see cref="DateTimeOffset.UtcNow"/> directly. This
/// small abstraction makes those rules deterministic and easy to test later.
/// </remarks>
public interface IApplicationClock
{
    /// <summary>
    /// Gets the current UTC timestamp.
    /// </summary>
    DateTimeOffset UtcNow { get; }
}

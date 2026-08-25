using Xunit;
using Sasd.FinanceControl.Application.Time;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class ApplicationClockContractTests
{
    [Fact]
    public void FakeClock_CanProvideDeterministicUtcTime()
    {
        // This small contract test demonstrates why application services should
        // depend on IApplicationClock instead of static system time.
        var expected = new DateTimeOffset(2026, 8, 25, 10, 0, 0, TimeSpan.Zero);
        IApplicationClock clock = new FakeClock(expected);

        Assert.Equal(expected, clock.UtcNow);
    }

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }
}

using Sasd.FinanceControl.App.Presentation;
using Xunit;

namespace Sasd.FinanceControl.App.Tests;

/// <summary>Regression tests for replaceable asynchronous UI requests.</summary>
public sealed class AsyncRequestGateTests
{
    [Fact]
    public void Begin_CancelsPreviousRequest_AndOnlyLatestGenerationIsCurrent()
    {
        using var gate = new AsyncRequestGate();
        var first = gate.Begin();

        var second = gate.Begin();

        Assert.True(first.CancellationToken.IsCancellationRequested);
        Assert.False(gate.IsCurrent(first.Generation));
        Assert.True(gate.IsCurrent(second.Generation));
        Assert.False(second.CancellationToken.IsCancellationRequested);
    }

    [Fact]
    public void CancelCurrent_InvalidatesCurrentGeneration()
    {
        using var gate = new AsyncRequestGate();
        var request = gate.Begin();

        gate.CancelCurrent();

        Assert.True(request.CancellationToken.IsCancellationRequested);
        Assert.False(gate.IsCurrent(request.Generation));
    }

    [Fact]
    public async Task OlderSlowRequest_CannotBecomeCurrentAfterNewerRequestFinishes()
    {
        using var gate = new AsyncRequestGate();
        var releaseOldRequest = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var oldRequest = gate.Begin();
        var oldCompletion = CompleteOldRequestAsync();

        var currentRequest = gate.Begin();
        Assert.True(gate.IsCurrent(currentRequest.Generation));

        releaseOldRequest.SetResult(true);
        var oldWasStillCurrent = await oldCompletion;

        Assert.False(oldWasStillCurrent);
        Assert.True(oldRequest.CancellationToken.IsCancellationRequested);
        Assert.True(gate.IsCurrent(currentRequest.Generation));

        async Task<bool> CompleteOldRequestAsync()
        {
            await releaseOldRequest.Task;
            return gate.IsCurrent(oldRequest.Generation);
        }
    }
}

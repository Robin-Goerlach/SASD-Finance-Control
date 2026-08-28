using Sasd.FinanceControl.App.Presentation;
using Xunit;

namespace Sasd.FinanceControl.App.Tests;

/// <summary>
/// Reproduces the event order that originally caused a second master-data row
/// to overwrite the previously selected row instead of being inserted.
/// </summary>
public sealed class EditorSessionRaceRegressionTests
{
    [Fact]
    public async Task NewCommandWhileSelectionLoadIsPending_LeavesNextSaveInCreateMode()
    {
        var session = new EditorSession();
        var previouslySelectedId = Guid.NewGuid();
        var selectionStarted = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var allowSelectionToFinish = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var staleSelection = SimulateSelectionChangedAsync();
        await selectionStarted.Task;

        // This represents the user pressing "Neu" while the selected row is
        // still being loaded asynchronously from SQLite.
        session.BeginCreate();

        // The old SelectionChanged handler now finishes late. It must not put
        // the editor back into Edit mode for the previously selected entity.
        allowSelectionToFinish.SetResult(true);
        var staleSelectionApplied = await staleSelection;

        Assert.False(staleSelectionApplied);
        Assert.Equal(EditorMode.Create, session.Mode);
        Assert.Null(session.EntityId);
        Assert.Equal("INSERT", DeterminePersistenceOperation(session));

        async Task<bool> SimulateSelectionChangedAsync()
        {
            var generation = session.BeginSelectionLoad();
            selectionStarted.SetResult(true);
            await allowSelectionToFinish.Task;
            return session.TryCompleteSelectionLoad(generation, previouslySelectedId);
        }
    }

    private static string DeterminePersistenceOperation(EditorSession session)
        => session.Mode == EditorMode.Edit && session.EntityId.HasValue
            ? "UPDATE"
            : "INSERT";
}

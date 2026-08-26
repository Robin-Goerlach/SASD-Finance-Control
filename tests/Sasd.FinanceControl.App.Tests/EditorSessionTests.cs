using Sasd.FinanceControl.App.Presentation;
using Xunit;

namespace Sasd.FinanceControl.App.Tests;

public sealed class EditorSessionTests
{
    [Fact]
    public void BeginCreate_ClearsPreviousEditIdentity()
    {
        var session = new EditorSession();
        var existingId = Guid.NewGuid();
        var selection = session.BeginSelectionLoad();
        Assert.True(session.TryCompleteSelectionLoad(selection, existingId));

        session.BeginCreate();

        Assert.Equal(EditorMode.Create, session.Mode);
        Assert.Null(session.EntityId);
    }

    [Fact]
    public void BeginCreate_InvalidatesOlderAsynchronousSelectionLoad()
    {
        var session = new EditorSession();
        var oldSelection = session.BeginSelectionLoad();

        session.BeginCreate();

        Assert.False(session.TryCompleteSelectionLoad(oldSelection, Guid.NewGuid()));
        Assert.Equal(EditorMode.Create, session.Mode);
        Assert.Null(session.EntityId);
    }

    [Fact]
    public void LaterUserSelection_CanLeaveCreateModeAndEnterEditMode()
    {
        var session = new EditorSession();
        session.BeginCreate();
        var selectedId = Guid.NewGuid();

        var currentSelection = session.BeginSelectionLoad();
        var completed = session.TryCompleteSelectionLoad(currentSelection, selectedId);

        Assert.True(completed);
        Assert.Equal(EditorMode.Edit, session.Mode);
        Assert.Equal(selectedId, session.EntityId!.Value);
    }

    [Fact]
    public void MarkSaved_ChangesCreateSessionToEditSession()
    {
        var session = new EditorSession();
        session.BeginCreate();
        var savedId = Guid.NewGuid();

        session.MarkSaved(savedId);

        Assert.Equal(EditorMode.Edit, session.Mode);
        Assert.Equal(savedId, session.EntityId!.Value);
    }
}

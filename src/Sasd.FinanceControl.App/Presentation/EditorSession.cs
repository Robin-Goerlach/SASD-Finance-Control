namespace Sasd.FinanceControl.App.Presentation;

/// <summary>
/// Describes the explicit editing state of a master/detail editor.
/// </summary>
public enum EditorMode
{
    /// <summary>No entity is currently being created or edited.</summary>
    None = 0,

    /// <summary>The editor represents a new entity that must be inserted.</summary>
    Create = 1,

    /// <summary>The editor represents an existing entity that may be updated.</summary>
    Edit = 2,
}

/// <summary>
/// Tracks create/edit state independently from the current WinForms grid selection.
/// </summary>
/// <remarks>
/// DataGridView selection events may be raised while a grid is rebound or while
/// <c>ClearSelection()</c> still leaves a current row. If save logic infers
/// "insert versus update" from that volatile selection, pressing <c>Neu</c> can
/// accidentally overwrite the previously selected record. This small state
/// object makes the user's explicit editor mode authoritative and uses a
/// generation number to discard stale asynchronous selection loads.
/// </remarks>
public sealed class EditorSession
{
    private int _generation;

    /// <summary>Gets the current editor mode.</summary>
    public EditorMode Mode { get; private set; }

    /// <summary>Gets the entity identifier when an existing record is edited.</summary>
    public Guid? EntityId { get; private set; }

    /// <summary>
    /// Starts a new create session and invalidates every in-flight selection load.
    /// </summary>
    public void BeginCreate()
    {
        _generation++;
        Mode = EditorMode.Create;
        EntityId = null;
    }

    /// <summary>
    /// Begins loading an entity selected by the user and returns a generation token.
    /// </summary>
    public int BeginSelectionLoad()
        => ++_generation;

    /// <summary>
    /// Completes a selection load if it is still current.
    /// </summary>
    /// <param name="generation">Generation returned by <see cref="BeginSelectionLoad"/>.</param>
    /// <param name="entityId">Identifier of the entity that was loaded.</param>
    /// <returns><see langword="true"/> when the selection is still current.</returns>
    public bool TryCompleteSelectionLoad(int generation, Guid entityId)
    {
        if (generation != _generation)
        {
            return false;
        }

        if (entityId == Guid.Empty)
        {
            throw new ArgumentException("An entity id is required.", nameof(entityId));
        }

        Mode = EditorMode.Edit;
        EntityId = entityId;
        return true;
    }

    /// <summary>
    /// Marks a successfully saved entity as the current edit target.
    /// </summary>
    public void MarkSaved(Guid entityId)
    {
        if (entityId == Guid.Empty)
        {
            throw new ArgumentException("An entity id is required.", nameof(entityId));
        }

        _generation++;
        Mode = EditorMode.Edit;
        EntityId = entityId;
    }

    /// <summary>Clears the editor and invalidates outstanding selection loads.</summary>
    public void Clear()
    {
        _generation++;
        Mode = EditorMode.None;
        EntityId = null;
    }
}

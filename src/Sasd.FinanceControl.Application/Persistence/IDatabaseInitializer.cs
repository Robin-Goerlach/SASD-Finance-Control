namespace Sasd.FinanceControl.Application.Persistence;

/// <summary>
/// Ensures that the local persistence store exists at the schema version
/// required by the running application.
/// </summary>
public interface IDatabaseInitializer
{
    /// <summary>
    /// Creates the database when necessary and applies all pending versioned
    /// migrations in order.
    /// </summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

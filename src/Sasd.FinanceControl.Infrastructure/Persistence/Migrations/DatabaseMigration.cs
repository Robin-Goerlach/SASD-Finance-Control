namespace Sasd.FinanceControl.Infrastructure.Persistence.Migrations;

/// <summary>
/// Describes one immutable, ordered database-schema migration.
/// </summary>
/// <param name="Version">Strictly increasing migration number.</param>
/// <param name="Name">Human-readable migration name.</param>
/// <param name="Sql">SQL applied exactly once.</param>
public sealed record DatabaseMigration(long Version, string Name, string Sql);

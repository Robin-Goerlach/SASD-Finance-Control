namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>Describes the operational lifecycle of a physical or durable asset.</summary>
public enum AssetStatus
{
    Planned,
    InUse,
    InStorage,
    Maintenance,
    Retired,
    Disposed,
    Lost,
}

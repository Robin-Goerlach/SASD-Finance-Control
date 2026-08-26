namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Defines the recurring cadence used for contract payment forecasts.
/// </summary>
public enum ContractPaymentFrequency
{
    /// <summary>No predictable payment schedule is stored.</summary>
    None = 0,

    /// <summary>A single expected payment exists.</summary>
    OneTime = 1,

    /// <summary>Payments are expected every month.</summary>
    Monthly = 2,

    /// <summary>Payments are expected every three months.</summary>
    Quarterly = 3,

    /// <summary>Payments are expected every six months.</summary>
    SemiAnnual = 4,

    /// <summary>Payments are expected once per year.</summary>
    Annual = 5,
}

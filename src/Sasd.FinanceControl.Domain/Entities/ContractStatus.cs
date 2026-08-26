namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Describes the lifecycle state of a contract or subscription.
/// </summary>
public enum ContractStatus
{
    /// <summary>The contract is being prepared and is not yet effective.</summary>
    Draft = 0,

    /// <summary>The contract is currently in force.</summary>
    Active = 1,

    /// <summary>Cancellation has been declared but the contract is still effective.</summary>
    NoticeGiven = 2,

    /// <summary>The contract has ended and no longer creates future obligations.</summary>
    Ended = 3,
}

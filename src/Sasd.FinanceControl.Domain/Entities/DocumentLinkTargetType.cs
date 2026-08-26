namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Identifies the business object to which an archived document is linked.
/// </summary>
/// <remarks>
/// Milestone 3 actively validates supplier links. The additional values reserve
/// stable semantic names for later bounded contexts without creating fake
/// foreign-key relationships before those domains exist.
/// </remarks>
public enum DocumentLinkTargetType
{
    Supplier = 1,
    Contract = 2,
    Invoice = 3,
    PurchaseOrder = 4,
    BankTransaction = 5,
    BankStatement = 6,
    Asset = 7,
    Project = 8,
    CostCenter = 9,
}

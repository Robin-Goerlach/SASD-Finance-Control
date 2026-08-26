namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Classifies documents stored in the local SASD Finance Control archive.
/// </summary>
/// <remarks>
/// The enum deliberately contains only broad business document classes. More
/// specialised invoice/contract sub-types belong to their later domain modules.
/// </remarks>
public enum DocumentType
{
    Other = 0,
    Invoice = 1,
    Contract = 2,
    BankStatement = 3,
    Order = 4,
    DeliveryNote = 5,
    Warranty = 6,
    Email = 7,
    Offer = 8,
    Cancellation = 9,
}

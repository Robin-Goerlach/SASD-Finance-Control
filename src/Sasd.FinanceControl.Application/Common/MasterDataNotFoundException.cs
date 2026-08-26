namespace Sasd.FinanceControl.Application.Common;

/// <summary>
/// Signals that master data requested by an application use case no longer
/// exists, for example because another operation changed the underlying data.
/// </summary>
public sealed class MasterDataNotFoundException : Exception
{
    /// <summary>Initializes the exception.</summary>
    public MasterDataNotFoundException(string message)
        : base(message)
    {
    }
}

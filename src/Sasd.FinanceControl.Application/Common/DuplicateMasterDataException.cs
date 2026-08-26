namespace Sasd.FinanceControl.Application.Common;

/// <summary>
/// Signals that a master-data write would violate a business uniqueness rule.
/// </summary>
public sealed class DuplicateMasterDataException : Exception
{
    /// <summary>Initializes the exception with a user-facing explanation.</summary>
    public DuplicateMasterDataException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes the exception and preserves the infrastructure cause.</summary>
    public DuplicateMasterDataException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

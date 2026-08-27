namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Allocates part or all of one immutable bank transaction to one supplier invoice.
/// </summary>
/// <remarks>
/// Allocation rows are append/void records. Corrections never mutate the bank
/// transaction and do not physically delete the historic allocation.
/// </remarks>
public sealed class InvoicePaymentAllocation
{
    private InvoicePaymentAllocation(
        Guid id,
        Guid invoiceId,
        int bankTransactionId,
        decimal amount,
        string? note,
        DateTimeOffset createdAtUtc,
        bool isVoided,
        DateTimeOffset? voidedAtUtc,
        string? voidReason)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("An allocation id is required.", nameof(id)) : id;
        InvoiceId = invoiceId == Guid.Empty ? throw new ArgumentException("An invoice id is required.", nameof(invoiceId)) : invoiceId;
        BankTransactionId = bankTransactionId > 0 ? bankTransactionId : throw new ArgumentOutOfRangeException(nameof(bankTransactionId));
        Amount = ValidateAmount(amount);
        Note = NormalizeOptional(note, 2000, nameof(note));
        CreatedAtUtc = createdAtUtc;
        IsVoided = isVoided;
        VoidedAtUtc = voidedAtUtc;
        VoidReason = NormalizeOptional(voidReason, 1000, nameof(voidReason));

        ValidateVoidState(createdAtUtc, isVoided, voidedAtUtc, VoidReason);
    }

    /// <summary>Gets the stable allocation identifier.</summary>
    public Guid Id { get; }
    public Guid InvoiceId { get; }
    public int BankTransactionId { get; }
    public decimal Amount { get; }
    public string? Note { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public bool IsVoided { get; private set; }
    public DateTimeOffset? VoidedAtUtc { get; private set; }
    public string? VoidReason { get; private set; }

    /// <summary>Creates a new active allocation.</summary>
    public static InvoicePaymentAllocation Create(
        Guid invoiceId,
        int bankTransactionId,
        decimal amount,
        string? note,
        DateTimeOffset createdAtUtc)
        => new(Guid.NewGuid(), invoiceId, bankTransactionId, amount, note, createdAtUtc, false, null, null);

    /// <summary>Restores persisted allocation history.</summary>
    public static InvoicePaymentAllocation Restore(
        Guid id,
        Guid invoiceId,
        int bankTransactionId,
        decimal amount,
        string? note,
        DateTimeOffset createdAtUtc,
        bool isVoided,
        DateTimeOffset? voidedAtUtc,
        string? voidReason)
        => new(id, invoiceId, bankTransactionId, amount, note, createdAtUtc, isVoided, voidedAtUtc, voidReason);

    /// <summary>Voids an allocation while retaining its audit history.</summary>
    public void Void(DateTimeOffset voidedAtUtc, string reason)
    {
        if (IsVoided)
        {
            throw new InvalidOperationException("The allocation is already voided.");
        }

        if (voidedAtUtc < CreatedAtUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(voidedAtUtc), "A void timestamp cannot precede creation.");
        }

        IsVoided = true;
        VoidedAtUtc = voidedAtUtc;
        VoidReason = NormalizeRequired(reason, 1000, nameof(reason));
    }

    private static void ValidateVoidState(
        DateTimeOffset createdAtUtc,
        bool isVoided,
        DateTimeOffset? voidedAtUtc,
        string? voidReason)
    {
        if (!isVoided && (voidedAtUtc is not null || voidReason is not null))
        {
            throw new ArgumentException("An active allocation cannot contain void metadata.");
        }

        if (isVoided && (voidedAtUtc is null || string.IsNullOrWhiteSpace(voidReason)))
        {
            throw new ArgumentException("A voided allocation requires timestamp and reason.");
        }

        if (voidedAtUtc is DateTimeOffset timestamp && timestamp < createdAtUtc)
        {
            throw new ArgumentException("A void timestamp cannot precede creation.", nameof(voidedAtUtc));
        }
    }

    private static decimal ValidateAmount(decimal amount)
        => amount > 0m && amount <= 1_000_000_000m
            ? decimal.Round(amount, 2, MidpointRounding.AwayFromZero)
            : throw new ArgumentOutOfRangeException(nameof(amount), "Allocation amount must be positive and plausible.");

    private static string NormalizeRequired(string value, int maxLength, string parameterName)
        => NormalizeOptional(value, maxLength, parameterName)
            ?? throw new ArgumentException("A value is required.", parameterName);

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength) throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        return normalized;
    }
}

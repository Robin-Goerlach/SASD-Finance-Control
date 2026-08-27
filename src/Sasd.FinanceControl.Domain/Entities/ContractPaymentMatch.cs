namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Links an immutable bank transaction to a contract as an actual observed payment.
/// </summary>
/// <remarks>
/// This is a semantic match, not a second monetary allocation. The same payment
/// may settle an invoice and simultaneously explain which contract caused it.
/// </remarks>
public sealed class ContractPaymentMatch
{
    private ContractPaymentMatch(
        Guid id,
        Guid contractId,
        int bankTransactionId,
        string? note,
        DateTimeOffset createdAtUtc,
        bool isVoided,
        DateTimeOffset? voidedAtUtc,
        string? voidReason)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("A match id is required.", nameof(id)) : id;
        ContractId = contractId == Guid.Empty ? throw new ArgumentException("A contract id is required.", nameof(contractId)) : contractId;
        BankTransactionId = bankTransactionId > 0 ? bankTransactionId : throw new ArgumentOutOfRangeException(nameof(bankTransactionId));
        Note = NormalizeOptional(note, 2000, nameof(note));
        CreatedAtUtc = createdAtUtc;
        IsVoided = isVoided;
        VoidedAtUtc = voidedAtUtc;
        VoidReason = NormalizeOptional(voidReason, 1000, nameof(voidReason));
        ValidateVoidState(createdAtUtc, isVoided, voidedAtUtc, VoidReason);
    }

    public Guid Id { get; }
    public Guid ContractId { get; }
    public int BankTransactionId { get; }
    public string? Note { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public bool IsVoided { get; private set; }
    public DateTimeOffset? VoidedAtUtc { get; private set; }
    public string? VoidReason { get; private set; }

    public static ContractPaymentMatch Create(Guid contractId, int bankTransactionId, string? note, DateTimeOffset createdAtUtc)
        => new(Guid.NewGuid(), contractId, bankTransactionId, note, createdAtUtc, false, null, null);

    public static ContractPaymentMatch Restore(Guid id, Guid contractId, int bankTransactionId, string? note, DateTimeOffset createdAtUtc, bool isVoided, DateTimeOffset? voidedAtUtc, string? voidReason)
        => new(id, contractId, bankTransactionId, note, createdAtUtc, isVoided, voidedAtUtc, voidReason);

    public void Void(DateTimeOffset voidedAtUtc, string reason)
    {
        if (IsVoided) throw new InvalidOperationException("The match is already voided.");
        if (voidedAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(voidedAtUtc), "A void timestamp cannot precede creation.");
        IsVoided = true;
        VoidedAtUtc = voidedAtUtc;
        VoidReason = NormalizeRequired(reason, 1000, nameof(reason));
    }

    private static void ValidateVoidState(DateTimeOffset createdAtUtc, bool isVoided, DateTimeOffset? voidedAtUtc, string? voidReason)
    {
        if (!isVoided && (voidedAtUtc is not null || voidReason is not null))
            throw new ArgumentException("An active match cannot contain void metadata.");
        if (isVoided && (voidedAtUtc is null || string.IsNullOrWhiteSpace(voidReason)))
            throw new ArgumentException("A voided match requires timestamp and reason.");
        if (voidedAtUtc is DateTimeOffset timestamp && timestamp < createdAtUtc)
            throw new ArgumentException("A void timestamp cannot precede creation.", nameof(voidedAtUtc));
    }

    private static string NormalizeRequired(string value, int maxLength, string parameterName)
        => NormalizeOptional(value, maxLength, parameterName) ?? throw new ArgumentException("A value is required.", parameterName);

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > maxLength) throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        return normalized;
    }
}

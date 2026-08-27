namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Allocates a net invoice-line amount to a project, a cost centre, or both.
/// </summary>
/// <remarks>
/// Net amounts are used deliberately: recoverable VAT is not treated as a
/// project/cost-centre expense. An allocation may carry both dimensions because
/// project and organisational responsibility answer different questions.
/// </remarks>
public sealed class InvoiceLineCostAllocation
{
    private InvoiceLineCostAllocation(
        Guid id,
        Guid invoiceLineId,
        Guid? projectId,
        Guid? costCenterId,
        decimal netAmount,
        string? note,
        DateTimeOffset createdAtUtc,
        bool isVoided,
        DateTimeOffset? voidedAtUtc,
        string? voidReason)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("An allocation id is required.", nameof(id)) : id;
        InvoiceLineId = invoiceLineId == Guid.Empty ? throw new ArgumentException("An invoice-line id is required.", nameof(invoiceLineId)) : invoiceLineId;
        if (projectId is null && costCenterId is null)
        {
            throw new ArgumentException("At least a project or a cost centre is required.");
        }
        if (projectId == Guid.Empty) throw new ArgumentException("A valid project id is required.", nameof(projectId));
        if (costCenterId == Guid.Empty) throw new ArgumentException("A valid cost-centre id is required.", nameof(costCenterId));
        if (netAmount == 0m || Math.Abs(netAmount) > 1_000_000_000m) throw new ArgumentOutOfRangeException(nameof(netAmount));

        ProjectId = projectId;
        CostCenterId = costCenterId;
        NetAmount = decimal.Round(netAmount, 2, MidpointRounding.AwayFromZero);
        Note = NormalizeOptional(note, 2000, nameof(note));
        CreatedAtUtc = createdAtUtc;
        IsVoided = isVoided;
        VoidedAtUtc = voidedAtUtc;
        VoidReason = NormalizeOptional(voidReason, 1000, nameof(voidReason));
        ValidateVoidState(createdAtUtc, isVoided, voidedAtUtc, VoidReason);
    }

    public Guid Id { get; }
    public Guid InvoiceLineId { get; }
    public Guid? ProjectId { get; }
    public Guid? CostCenterId { get; }
    public decimal NetAmount { get; }
    public string? Note { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public bool IsVoided { get; private set; }
    public DateTimeOffset? VoidedAtUtc { get; private set; }
    public string? VoidReason { get; private set; }

    public static InvoiceLineCostAllocation Create(Guid invoiceLineId, Guid? projectId, Guid? costCenterId, decimal netAmount, string? note, DateTimeOffset createdAtUtc)
        => new(Guid.NewGuid(), invoiceLineId, projectId, costCenterId, netAmount, note, createdAtUtc, false, null, null);

    public static InvoiceLineCostAllocation Restore(Guid id, Guid invoiceLineId, Guid? projectId, Guid? costCenterId, decimal netAmount, string? note, DateTimeOffset createdAtUtc, bool isVoided, DateTimeOffset? voidedAtUtc, string? voidReason)
        => new(id, invoiceLineId, projectId, costCenterId, netAmount, note, createdAtUtc, isVoided, voidedAtUtc, voidReason);

    public void Void(DateTimeOffset voidedAtUtc, string reason)
    {
        if (IsVoided) throw new InvalidOperationException("The allocation is already voided.");
        if (voidedAtUtc < CreatedAtUtc) throw new ArgumentOutOfRangeException(nameof(voidedAtUtc), "A void timestamp cannot precede creation.");
        IsVoided = true;
        VoidedAtUtc = voidedAtUtc;
        VoidReason = NormalizeRequired(reason, 1000, nameof(reason));
    }

    private static void ValidateVoidState(DateTimeOffset createdAtUtc, bool isVoided, DateTimeOffset? voidedAtUtc, string? voidReason)
    {
        if (!isVoided && (voidedAtUtc is not null || voidReason is not null))
            throw new ArgumentException("An active allocation cannot contain void metadata.");
        if (isVoided && (voidedAtUtc is null || string.IsNullOrWhiteSpace(voidReason)))
            throw new ArgumentException("A voided allocation requires timestamp and reason.");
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

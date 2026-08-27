namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents one incoming supplier invoice including its stable line items.
/// </summary>
/// <remarks>
/// The invoice explains a liability but does not assert that money has moved.
/// Actual payment remains represented exclusively by immutable bank
/// transactions. Milestone 8 connects both concepts through explicit payment allocations.
/// </remarks>
public sealed class Invoice
{
    private List<InvoiceLine> _lines;

    private Invoice(
        Guid id,
        string invoiceNumber,
        Guid supplierId,
        string? externalInvoiceNumber,
        DateOnly invoiceDate,
        DateOnly? dueDate,
        DateOnly? servicePeriodFrom,
        DateOnly? servicePeriodTo,
        InvoiceStatus status,
        string currencyCode,
        string? notes,
        IReadOnlyCollection<InvoiceLine> lines)
    {
        Id = id == Guid.Empty
            ? throw new ArgumentException("An invoice id is required.", nameof(id))
            : id;
        InvoiceNumber = NormalizeRequired(invoiceNumber, 40, nameof(invoiceNumber));
        _lines = [];

        Apply(
            supplierId,
            externalInvoiceNumber,
            invoiceDate,
            dueDate,
            servicePeriodFrom,
            servicePeriodTo,
            status,
            currencyCode,
            notes,
            lines);
    }

    /// <summary>Gets the stable technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the SASD-internal human-readable invoice number.</summary>
    public string InvoiceNumber { get; }

    /// <summary>Gets the supplier to which the invoice belongs.</summary>
    public Guid SupplierId { get; private set; }

    /// <summary>Gets the invoice number printed by the supplier, if available.</summary>
    public string? ExternalInvoiceNumber { get; private set; }

    /// <summary>Gets the invoice issue date.</summary>
    public DateOnly InvoiceDate { get; private set; }

    /// <summary>Gets the contractual due date, if known.</summary>
    public DateOnly? DueDate { get; private set; }

    /// <summary>Gets the optional beginning of the invoiced service period.</summary>
    public DateOnly? ServicePeriodFrom { get; private set; }

    /// <summary>Gets the optional end of the invoiced service period.</summary>
    public DateOnly? ServicePeriodTo { get; private set; }

    /// <summary>Gets the invoice lifecycle status.</summary>
    public InvoiceStatus Status { get; private set; }

    /// <summary>Gets the ISO-like three-letter invoice currency.</summary>
    public string CurrencyCode { get; private set; } = "EUR";

    /// <summary>Gets optional internal notes.</summary>
    public string? Notes { get; private set; }

    /// <summary>Gets the ordered invoice lines.</summary>
    public IReadOnlyList<InvoiceLine> Lines => _lines;

    /// <summary>Gets the net total calculated from all line items.</summary>
    public decimal NetAmount => _lines.Sum(line => line.NetAmount);

    /// <summary>Gets the tax total calculated from all line items.</summary>
    public decimal TaxAmount => _lines.Sum(line => line.TaxAmount);

    /// <summary>Gets the gross total calculated from all line items.</summary>
    public decimal GrossAmount => _lines.Sum(line => line.GrossAmount);

    /// <summary>Creates a new invoice.</summary>
    public static Invoice Create(
        string invoiceNumber,
        Guid supplierId,
        string? externalInvoiceNumber,
        DateOnly invoiceDate,
        DateOnly? dueDate,
        DateOnly? servicePeriodFrom,
        DateOnly? servicePeriodTo,
        InvoiceStatus status,
        string currencyCode,
        string? notes,
        IReadOnlyCollection<InvoiceLine> lines)
        => new(
            Guid.NewGuid(),
            invoiceNumber,
            supplierId,
            externalInvoiceNumber,
            invoiceDate,
            dueDate,
            servicePeriodFrom,
            servicePeriodTo,
            status,
            currencyCode,
            notes,
            lines);

    /// <summary>Restores a persisted invoice.</summary>
    public static Invoice Restore(
        Guid id,
        string invoiceNumber,
        Guid supplierId,
        string? externalInvoiceNumber,
        DateOnly invoiceDate,
        DateOnly? dueDate,
        DateOnly? servicePeriodFrom,
        DateOnly? servicePeriodTo,
        InvoiceStatus status,
        string currencyCode,
        string? notes,
        IReadOnlyCollection<InvoiceLine> lines)
        => new(
            id,
            invoiceNumber,
            supplierId,
            externalInvoiceNumber,
            invoiceDate,
            dueDate,
            servicePeriodFrom,
            servicePeriodTo,
            status,
            currencyCode,
            notes,
            lines);

    /// <summary>Updates editable business information while preserving identity.</summary>
    public void Update(
        Guid supplierId,
        string? externalInvoiceNumber,
        DateOnly invoiceDate,
        DateOnly? dueDate,
        DateOnly? servicePeriodFrom,
        DateOnly? servicePeriodTo,
        InvoiceStatus status,
        string currencyCode,
        string? notes,
        IReadOnlyCollection<InvoiceLine> lines)
        => Apply(
            supplierId,
            externalInvoiceNumber,
            invoiceDate,
            dueDate,
            servicePeriodFrom,
            servicePeriodTo,
            status,
            currencyCode,
            notes,
            lines);

    private void Apply(
        Guid supplierId,
        string? externalInvoiceNumber,
        DateOnly invoiceDate,
        DateOnly? dueDate,
        DateOnly? servicePeriodFrom,
        DateOnly? servicePeriodTo,
        InvoiceStatus status,
        string currencyCode,
        string? notes,
        IReadOnlyCollection<InvoiceLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (supplierId == Guid.Empty)
        {
            throw new ArgumentException("A supplier id is required.", nameof(supplierId));
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown invoice status.");
        }

        if (dueDate is DateOnly due && due < invoiceDate)
        {
            throw new ArgumentException("The due date must not be before the invoice date.", nameof(dueDate));
        }

        if (servicePeriodFrom is DateOnly from
            && servicePeriodTo is DateOnly to
            && from > to)
        {
            throw new ArgumentException("The service period start must not be after its end.", nameof(servicePeriodFrom));
        }

        var materializedLines = lines.OrderBy(line => line.Position).ToList();
        if (materializedLines.Select(line => line.Id).Distinct().Count() != materializedLines.Count)
        {
            throw new ArgumentException("Invoice-line identifiers must be unique.", nameof(lines));
        }

        if (materializedLines.Select(line => line.Position).Distinct().Count() != materializedLines.Count)
        {
            throw new ArgumentException("Invoice-line positions must be unique.", nameof(lines));
        }

        if (status != InvoiceStatus.Draft && materializedLines.Count == 0)
        {
            throw new ArgumentException("A non-draft invoice requires at least one line item.", nameof(lines));
        }

        if (status is InvoiceStatus.Open or InvoiceStatus.Disputed
            && materializedLines.Sum(line => line.GrossAmount) <= 0m)
        {
            throw new ArgumentException("An open or disputed invoice must have a positive gross amount.", nameof(lines));
        }

        SupplierId = supplierId;
        ExternalInvoiceNumber = NormalizeOptional(externalInvoiceNumber, 120, nameof(externalInvoiceNumber));
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        ServicePeriodFrom = servicePeriodFrom;
        ServicePeriodTo = servicePeriodTo;
        Status = status;
        CurrencyCode = NormalizeCurrencyCode(currencyCode);
        Notes = NormalizeOptional(notes, 6000, nameof(notes));
        _lines = materializedLines;
    }

    private static string NormalizeCurrencyCode(string value)
    {
        var normalized = NormalizeRequired(value, 3, nameof(value)).ToUpperInvariant();
        if (normalized.Length != 3 || normalized.Any(character => !char.IsAsciiLetterUpper(character)))
        {
            throw new ArgumentException("The currency code must contain exactly three letters.", nameof(value));
        }

        return normalized;
    }

    private static string NormalizeRequired(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A value is required.", parameterName);
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
        {
            throw new ArgumentException($"The value may not exceed {maxLength} characters.", parameterName);
        }

        return normalized;
    }
}

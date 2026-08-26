namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents one stable line item of an incoming supplier invoice.
/// </summary>
/// <remarks>
/// A line receives its own GUID because later milestones will allocate one
/// invoice line to projects and/or cost centres. Keeping the identifier stable
/// now avoids having to redesign historic invoice data when cost allocation is
/// introduced.
/// </remarks>
public sealed class InvoiceLine
{
    private InvoiceLine(
        Guid id,
        int position,
        string description,
        decimal quantity,
        string? unit,
        decimal unitPriceNet,
        decimal taxRatePercent)
    {
        Id = id == Guid.Empty
            ? throw new ArgumentException("An invoice-line id is required.", nameof(id))
            : id;

        if (position <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(position), "The line position must be greater than zero.");
        }

        if (quantity <= 0m || quantity > 1_000_000m)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "The quantity must be greater than zero and within a plausible range.");
        }

        if (unitPriceNet < -100_000_000m || unitPriceNet > 100_000_000m)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPriceNet), "The unit price is outside the supported range.");
        }

        if (taxRatePercent < 0m || taxRatePercent > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(taxRatePercent), "The tax rate must be between 0 and 100 percent.");
        }

        Position = position;
        Description = NormalizeRequired(description, 1000, nameof(description));
        Quantity = quantity;
        Unit = NormalizeOptional(unit, 40, nameof(unit));
        UnitPriceNet = unitPriceNet;
        TaxRatePercent = taxRatePercent;

        // Finance Control works with currency amounts at cent precision. The
        // underlying quantity/unit-price values stay exact decimals while the
        // monetary line totals are rounded in a deterministic commercial way.
        NetAmount = RoundMoney(quantity * unitPriceNet);
        TaxAmount = RoundMoney(NetAmount * taxRatePercent / 100m);
        GrossAmount = NetAmount + TaxAmount;
    }

    /// <summary>Gets the stable line identifier used by future allocation modules.</summary>
    public Guid Id { get; }

    /// <summary>Gets the one-based position within the invoice.</summary>
    public int Position { get; }

    /// <summary>Gets the supplier's line description.</summary>
    public string Description { get; }

    /// <summary>Gets the invoiced quantity.</summary>
    public decimal Quantity { get; }

    /// <summary>Gets an optional unit such as Stück, Monat or Stunde.</summary>
    public string? Unit { get; }

    /// <summary>Gets the net price per unit.</summary>
    public decimal UnitPriceNet { get; }

    /// <summary>Gets the VAT/tax rate in percent.</summary>
    public decimal TaxRatePercent { get; }

    /// <summary>Gets the rounded net line total.</summary>
    public decimal NetAmount { get; }

    /// <summary>Gets the rounded tax amount for this line.</summary>
    public decimal TaxAmount { get; }

    /// <summary>Gets the gross line total.</summary>
    public decimal GrossAmount { get; }

    /// <summary>Creates a new line with a new stable identifier.</summary>
    public static InvoiceLine Create(
        int position,
        string description,
        decimal quantity,
        string? unit,
        decimal unitPriceNet,
        decimal taxRatePercent)
        => new(Guid.NewGuid(), position, description, quantity, unit, unitPriceNet, taxRatePercent);

    /// <summary>
    /// Rebuilds an existing line while preserving its identifier during invoice editing.
    /// </summary>
    public static InvoiceLine Revise(
        Guid id,
        int position,
        string description,
        decimal quantity,
        string? unit,
        decimal unitPriceNet,
        decimal taxRatePercent)
        => new(id, position, description, quantity, unit, unitPriceNet, taxRatePercent);

    /// <summary>Restores a persisted line.</summary>
    public static InvoiceLine Restore(
        Guid id,
        int position,
        string description,
        decimal quantity,
        string? unit,
        decimal unitPriceNet,
        decimal taxRatePercent)
        => new(id, position, description, quantity, unit, unitPriceNet, taxRatePercent);

    private static decimal RoundMoney(decimal value)
        => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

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

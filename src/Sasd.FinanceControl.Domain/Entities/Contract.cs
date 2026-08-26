namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents one supplier contract, subscription or comparable recurring
/// commercial obligation managed by SASD Finance Control.
/// </summary>
/// <remarks>
/// The aggregate stores descriptive contract data and the rule needed to
/// calculate expected payments. It does not store actual payments; those remain
/// immutable bank transactions and will be reconciled through explicit links in
/// a later milestone.
/// </remarks>
public sealed class Contract
{
    private const int MaxTitleLength = 240;
    private const int MaxTypeLength = 100;
    private const int MaxExternalNumberLength = 120;
    private const int MaxNotesLength = 6000;
    private const int MaxProjectionEntries = 600;

    private Contract(
        Guid id,
        string contractNumber,
        Guid supplierId,
        string title,
        string contractType,
        string? externalContractNumber,
        ContractStatus status,
        DateOnly startDate,
        DateOnly? endDate,
        DateOnly? nextCancellationDeadline,
        int? noticePeriodDays,
        bool autoRenewal,
        int? renewalPeriodMonths,
        decimal? expectedAmount,
        string currencyCode,
        ContractPaymentFrequency paymentFrequency,
        DateOnly? firstExpectedPaymentDate,
        string? notes)
    {
        Id = id == Guid.Empty
            ? throw new ArgumentException("A contract id is required.", nameof(id))
            : id;
        ContractNumber = NormalizeRequired(contractNumber, 32, nameof(contractNumber));
        SupplierId = supplierId == Guid.Empty
            ? throw new ArgumentException("A supplier id is required.", nameof(supplierId))
            : supplierId;
        Title = NormalizeRequired(title, MaxTitleLength, nameof(title));
        ContractType = NormalizeRequired(contractType, MaxTypeLength, nameof(contractType));
        ExternalContractNumber = NormalizeOptional(
            externalContractNumber,
            MaxExternalNumberLength,
            nameof(externalContractNumber));
        Status = ValidateStatus(status);
        StartDate = startDate;
        EndDate = ValidateEndDate(startDate, endDate);
        ValidateLifecycle(Status, EndDate);
        NextCancellationDeadline = nextCancellationDeadline;
        NoticePeriodDays = ValidateNoticePeriod(noticePeriodDays);
        AutoRenewal = autoRenewal;
        RenewalPeriodMonths = ValidateRenewal(autoRenewal, renewalPeriodMonths);
        CurrencyCode = NormalizeCurrency(currencyCode);
        PaymentFrequency = paymentFrequency;
        (ExpectedAmount, FirstExpectedPaymentDate) = ValidatePaymentSchedule(
            expectedAmount,
            paymentFrequency,
            firstExpectedPaymentDate);
        Notes = NormalizeOptional(notes, MaxNotesLength, nameof(notes));
    }

    /// <summary>Gets the stable technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the human-readable SASD contract number.</summary>
    public string ContractNumber { get; }

    /// <summary>Gets the owning supplier identifier.</summary>
    public Guid SupplierId { get; private set; }

    /// <summary>Gets the display title of the contract.</summary>
    public string Title { get; private set; }

    /// <summary>Gets the user-maintained contract type, for example Hosting or Versicherung.</summary>
    public string ContractType { get; private set; }

    /// <summary>Gets the supplier's external contract/account number when known.</summary>
    public string? ExternalContractNumber { get; private set; }

    /// <summary>Gets the lifecycle status.</summary>
    public ContractStatus Status { get; private set; }

    /// <summary>Gets the contractual start date.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Gets the known or planned end date when applicable.</summary>
    public DateOnly? EndDate { get; private set; }

    /// <summary>Gets the next concrete cancellation deadline when known.</summary>
    public DateOnly? NextCancellationDeadline { get; private set; }

    /// <summary>Gets the contractual notice period in calendar days when known.</summary>
    public int? NoticePeriodDays { get; private set; }

    /// <summary>Gets whether the contract renews automatically.</summary>
    public bool AutoRenewal { get; private set; }

    /// <summary>Gets the renewal period in months for automatically renewing contracts.</summary>
    public int? RenewalPeriodMonths { get; private set; }

    /// <summary>Gets the expected gross cash amount for one scheduled payment.</summary>
    public decimal? ExpectedAmount { get; private set; }

    /// <summary>Gets the ISO-style three-letter contract currency.</summary>
    public string CurrencyCode { get; private set; }

    /// <summary>Gets the expected payment cadence.</summary>
    public ContractPaymentFrequency PaymentFrequency { get; private set; }

    /// <summary>Gets the anchor date of the expected payment schedule.</summary>
    public DateOnly? FirstExpectedPaymentDate { get; private set; }

    /// <summary>Gets internal free-form notes.</summary>
    public string? Notes { get; private set; }

    /// <summary>Creates a new contract using a previously reserved SASD contract number.</summary>
    public static Contract Create(
        string contractNumber,
        Guid supplierId,
        string title,
        string contractType,
        string? externalContractNumber,
        ContractStatus status,
        DateOnly startDate,
        DateOnly? endDate,
        DateOnly? nextCancellationDeadline,
        int? noticePeriodDays,
        bool autoRenewal,
        int? renewalPeriodMonths,
        decimal? expectedAmount,
        string currencyCode,
        ContractPaymentFrequency paymentFrequency,
        DateOnly? firstExpectedPaymentDate,
        string? notes)
        => new(
            Guid.NewGuid(),
            contractNumber,
            supplierId,
            title,
            contractType,
            externalContractNumber,
            status,
            startDate,
            endDate,
            nextCancellationDeadline,
            noticePeriodDays,
            autoRenewal,
            renewalPeriodMonths,
            expectedAmount,
            currencyCode,
            paymentFrequency,
            firstExpectedPaymentDate,
            notes);

    /// <summary>Restores a persisted contract while re-validating all invariants.</summary>
    public static Contract Restore(
        Guid id,
        string contractNumber,
        Guid supplierId,
        string title,
        string contractType,
        string? externalContractNumber,
        ContractStatus status,
        DateOnly startDate,
        DateOnly? endDate,
        DateOnly? nextCancellationDeadline,
        int? noticePeriodDays,
        bool autoRenewal,
        int? renewalPeriodMonths,
        decimal? expectedAmount,
        string currencyCode,
        ContractPaymentFrequency paymentFrequency,
        DateOnly? firstExpectedPaymentDate,
        string? notes)
        => new(
            id,
            contractNumber,
            supplierId,
            title,
            contractType,
            externalContractNumber,
            status,
            startDate,
            endDate,
            nextCancellationDeadline,
            noticePeriodDays,
            autoRenewal,
            renewalPeriodMonths,
            expectedAmount,
            currencyCode,
            paymentFrequency,
            firstExpectedPaymentDate,
            notes);

    /// <summary>Updates editable contract data while preserving id and SASD contract number.</summary>
    public void Update(
        Guid supplierId,
        string title,
        string contractType,
        string? externalContractNumber,
        ContractStatus status,
        DateOnly startDate,
        DateOnly? endDate,
        DateOnly? nextCancellationDeadline,
        int? noticePeriodDays,
        bool autoRenewal,
        int? renewalPeriodMonths,
        decimal? expectedAmount,
        string currencyCode,
        ContractPaymentFrequency paymentFrequency,
        DateOnly? firstExpectedPaymentDate,
        string? notes)
    {
        if (supplierId == Guid.Empty)
        {
            throw new ArgumentException("A supplier id is required.", nameof(supplierId));
        }

        SupplierId = supplierId;
        Title = NormalizeRequired(title, MaxTitleLength, nameof(title));
        ContractType = NormalizeRequired(contractType, MaxTypeLength, nameof(contractType));
        ExternalContractNumber = NormalizeOptional(
            externalContractNumber,
            MaxExternalNumberLength,
            nameof(externalContractNumber));
        Status = ValidateStatus(status);
        StartDate = startDate;
        EndDate = ValidateEndDate(startDate, endDate);
        ValidateLifecycle(Status, EndDate);
        NextCancellationDeadline = nextCancellationDeadline;
        NoticePeriodDays = ValidateNoticePeriod(noticePeriodDays);
        AutoRenewal = autoRenewal;
        RenewalPeriodMonths = ValidateRenewal(autoRenewal, renewalPeriodMonths);
        CurrencyCode = NormalizeCurrency(currencyCode);
        PaymentFrequency = paymentFrequency;
        (ExpectedAmount, FirstExpectedPaymentDate) = ValidatePaymentSchedule(
            expectedAmount,
            paymentFrequency,
            firstExpectedPaymentDate);
        Notes = NormalizeOptional(notes, MaxNotesLength, nameof(notes));
    }

    /// <summary>
    /// Calculates expected payment occurrences in a requested date range.
    /// </summary>
    /// <remarks>
    /// The calculation always uses the original anchor date for month-based
    /// intervals. This avoids date drift such as 31 Jan -> 29 Feb -> 29 Mar.
    /// Instead, Jan/Mar remain anchored to the 31st where the calendar permits.
    /// </remarks>
    public IReadOnlyList<ExpectedContractPayment> CalculateExpectedPayments(
        DateOnly fromInclusive,
        DateOnly throughInclusive)
    {
        if (throughInclusive < fromInclusive)
        {
            throw new ArgumentException("The projection end date must not be before the start date.", nameof(throughInclusive));
        }

        if (PaymentFrequency == ContractPaymentFrequency.None ||
            ExpectedAmount is null ||
            FirstExpectedPaymentDate is null)
        {
            return Array.Empty<ExpectedContractPayment>();
        }

        var results = new List<ExpectedContractPayment>();
        var sequence = 1;

        while (sequence <= MaxProjectionEntries)
        {
            var dueDate = CalculateDueDate(FirstExpectedPaymentDate.Value, PaymentFrequency, sequence - 1);
            if (dueDate > throughInclusive)
            {
                break;
            }

            if (EndDate is DateOnly endDate && dueDate > endDate)
            {
                break;
            }

            if (dueDate >= fromInclusive)
            {
                results.Add(new ExpectedContractPayment(
                    dueDate,
                    ExpectedAmount.Value,
                    CurrencyCode,
                    sequence));
            }

            if (PaymentFrequency == ContractPaymentFrequency.OneTime)
            {
                break;
            }

            sequence++;
        }

        if (sequence > MaxProjectionEntries)
        {
            throw new InvalidOperationException(
                "The requested contract payment projection exceeds the safety limit of 600 entries.");
        }

        return results;
    }

    private static DateOnly CalculateDueDate(
        DateOnly anchor,
        ContractPaymentFrequency frequency,
        int zeroBasedSequence)
        => frequency switch
        {
            ContractPaymentFrequency.OneTime => anchor,
            ContractPaymentFrequency.Monthly => anchor.AddMonths(zeroBasedSequence),
            ContractPaymentFrequency.Quarterly => anchor.AddMonths(zeroBasedSequence * 3),
            ContractPaymentFrequency.SemiAnnual => anchor.AddMonths(zeroBasedSequence * 6),
            ContractPaymentFrequency.Annual => anchor.AddYears(zeroBasedSequence),
            _ => throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unsupported payment frequency."),
        };

    private static ContractStatus ValidateStatus(ContractStatus status)
        => Enum.IsDefined(status)
            ? status
            : throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown contract status.");

    private static void ValidateLifecycle(ContractStatus status, DateOnly? endDate)
    {
        if (status == ContractStatus.Ended && endDate is null)
        {
            throw new ArgumentException(
                "An ended contract requires an end date.",
                nameof(endDate));
        }
    }

    private static DateOnly? ValidateEndDate(DateOnly startDate, DateOnly? endDate)
    {
        if (endDate is DateOnly value && value < startDate)
        {
            throw new ArgumentException("The contract end date must not be before the start date.", nameof(endDate));
        }

        return endDate;
    }

    private static int? ValidateNoticePeriod(int? noticePeriodDays)
    {
        if (noticePeriodDays is < 0 or > 3650)
        {
            throw new ArgumentOutOfRangeException(
                nameof(noticePeriodDays),
                "The notice period must be between 0 and 3650 calendar days.");
        }

        return noticePeriodDays;
    }

    private static int? ValidateRenewal(bool autoRenewal, int? renewalPeriodMonths)
    {
        if (!autoRenewal)
        {
            return null;
        }

        if (renewalPeriodMonths is null or < 1 or > 120)
        {
            throw new ArgumentOutOfRangeException(
                nameof(renewalPeriodMonths),
                "An automatically renewing contract requires a renewal period between 1 and 120 months.");
        }

        return renewalPeriodMonths;
    }

    private static (decimal? Amount, DateOnly? FirstDate) ValidatePaymentSchedule(
        decimal? expectedAmount,
        ContractPaymentFrequency frequency,
        DateOnly? firstExpectedPaymentDate)
    {
        if (!Enum.IsDefined(frequency))
        {
            throw new ArgumentOutOfRangeException(nameof(frequency), frequency, "Unknown payment frequency.");
        }

        if (frequency == ContractPaymentFrequency.None)
        {
            if (expectedAmount is not null || firstExpectedPaymentDate is not null)
            {
                throw new ArgumentException(
                    "A contract without a payment frequency must not define an expected amount or first payment date.");
            }

            return (null, null);
        }

        if (expectedAmount is null || expectedAmount <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expectedAmount),
                "A positive expected amount is required when a payment frequency is configured.");
        }

        if (firstExpectedPaymentDate is null)
        {
            throw new ArgumentException(
                "The first expected payment date is required when a payment frequency is configured.",
                nameof(firstExpectedPaymentDate));
        }

        return (expectedAmount, firstExpectedPaymentDate);
    }

    private static string NormalizeCurrency(string value)
    {
        var normalized = NormalizeRequired(value, 3, nameof(value)).ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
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

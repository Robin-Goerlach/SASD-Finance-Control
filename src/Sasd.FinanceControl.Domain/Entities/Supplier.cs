using System.Net.Mail;

namespace Sasd.FinanceControl.Domain.Entities;

/// <summary>
/// Represents a supplier or service provider with whom SASD has a business
/// relationship.
/// </summary>
/// <remarks>
/// Milestone 2 turns the supplier into persisted master data while deliberately
/// keeping contracts, invoices and orders outside this aggregate. Historical
/// references are protected by activation/deactivation instead of deletion.
/// </remarks>
public sealed class Supplier
{
    private const int MaxNameLength = 200;
    private const int MaxTypeLength = 100;
    private const int MaxNotesLength = 4000;

    private Supplier(
        Guid id,
        string supplierNumber,
        string supplierName,
        string supplierType,
        string? contactPerson,
        string? email,
        string? phone,
        string? website,
        string? street,
        string? postalCode,
        string? city,
        string? countryCode,
        string? taxId,
        string? customerNumber,
        int? paymentTermsDays,
        string? notes,
        bool isActive)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("A supplier id is required.", nameof(id)) : id;
        SupplierNumber = NormalizeRequired(supplierNumber, 32, nameof(supplierNumber));
        SupplierName = NormalizeRequired(supplierName, MaxNameLength, nameof(supplierName));
        SupplierType = NormalizeRequired(supplierType, MaxTypeLength, nameof(supplierType));
        ContactPerson = NormalizeOptional(contactPerson, 200, nameof(contactPerson));
        Email = NormalizeEmail(email);
        Phone = NormalizeOptional(phone, 80, nameof(phone));
        Website = NormalizeWebsite(website);
        Street = NormalizeOptional(street, 200, nameof(street));
        PostalCode = NormalizeOptional(postalCode, 30, nameof(postalCode));
        City = NormalizeOptional(city, 120, nameof(city));
        CountryCode = NormalizeCountryCode(countryCode);
        TaxId = NormalizeOptional(taxId, 80, nameof(taxId));
        CustomerNumber = NormalizeOptional(customerNumber, 80, nameof(customerNumber));
        PaymentTermsDays = ValidatePaymentTerms(paymentTermsDays);
        Notes = NormalizeOptional(notes, MaxNotesLength, nameof(notes));
        IsActive = isActive;
    }

    /// <summary>Gets the stable technical identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the human-readable SASD supplier number.</summary>
    public string SupplierNumber { get; private set; }

    /// <summary>Gets the supplier's display name.</summary>
    public string SupplierName { get; private set; }

    /// <summary>Gets the supplier classification, for example Hosting.</summary>
    public string SupplierType { get; private set; }

    /// <summary>Gets the primary contact person, when known.</summary>
    public string? ContactPerson { get; private set; }

    /// <summary>Gets the primary e-mail address, when known.</summary>
    public string? Email { get; private set; }

    /// <summary>Gets the primary telephone number, when known.</summary>
    public string? Phone { get; private set; }

    /// <summary>Gets the supplier website, when known.</summary>
    public string? Website { get; private set; }

    /// <summary>Gets the street/address line.</summary>
    public string? Street { get; private set; }

    /// <summary>Gets the postal code.</summary>
    public string? PostalCode { get; private set; }

    /// <summary>Gets the city.</summary>
    public string? City { get; private set; }

    /// <summary>Gets the ISO-style two-letter country code, when supplied.</summary>
    public string? CountryCode { get; private set; }

    /// <summary>Gets a VAT/tax identifier supplied for this business partner.</summary>
    public string? TaxId { get; private set; }

    /// <summary>Gets SASD's customer number at this supplier, when known.</summary>
    public string? CustomerNumber { get; private set; }

    /// <summary>Gets the usual contractual payment term in calendar days.</summary>
    public int? PaymentTermsDays { get; private set; }

    /// <summary>Gets free-form internal notes.</summary>
    public string? Notes { get; private set; }

    /// <summary>Gets whether the supplier is available for current business use.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Creates new supplier master data with a generated supplier number.
    /// </summary>
    public static Supplier Create(
        string supplierNumber,
        string supplierName,
        string supplierType,
        string? contactPerson = null,
        string? email = null,
        string? phone = null,
        string? website = null,
        string? street = null,
        string? postalCode = null,
        string? city = null,
        string? countryCode = null,
        string? taxId = null,
        string? customerNumber = null,
        int? paymentTermsDays = null,
        string? notes = null)
    {
        return new Supplier(
            Guid.NewGuid(), supplierNumber, supplierName, supplierType,
            contactPerson, email, phone, website, street, postalCode, city,
            countryCode, taxId, customerNumber, paymentTermsDays, notes,
            isActive: true);
    }

    /// <summary>
    /// Restores supplier master data read from persistence.
    /// </summary>
    /// <remarks>
    /// This factory performs the same invariant validation as normal creation,
    /// so corrupted persistence data fails loudly rather than silently entering
    /// the domain model.
    /// </remarks>
    public static Supplier Restore(
        Guid id,
        string supplierNumber,
        string supplierName,
        string supplierType,
        string? contactPerson,
        string? email,
        string? phone,
        string? website,
        string? street,
        string? postalCode,
        string? city,
        string? countryCode,
        string? taxId,
        string? customerNumber,
        int? paymentTermsDays,
        string? notes,
        bool isActive)
    {
        return new Supplier(
            id, supplierNumber, supplierName, supplierType, contactPerson, email,
            phone, website, street, postalCode, city, countryCode, taxId,
            customerNumber, paymentTermsDays, notes, isActive);
    }

    /// <summary>Updates editable supplier master data.</summary>
    public void Update(
        string supplierName,
        string supplierType,
        string? contactPerson,
        string? email,
        string? phone,
        string? website,
        string? street,
        string? postalCode,
        string? city,
        string? countryCode,
        string? taxId,
        string? customerNumber,
        int? paymentTermsDays,
        string? notes)
    {
        SupplierName = NormalizeRequired(supplierName, MaxNameLength, nameof(supplierName));
        SupplierType = NormalizeRequired(supplierType, MaxTypeLength, nameof(supplierType));
        ContactPerson = NormalizeOptional(contactPerson, 200, nameof(contactPerson));
        Email = NormalizeEmail(email);
        Phone = NormalizeOptional(phone, 80, nameof(phone));
        Website = NormalizeWebsite(website);
        Street = NormalizeOptional(street, 200, nameof(street));
        PostalCode = NormalizeOptional(postalCode, 30, nameof(postalCode));
        City = NormalizeOptional(city, 120, nameof(city));
        CountryCode = NormalizeCountryCode(countryCode);
        TaxId = NormalizeOptional(taxId, 80, nameof(taxId));
        CustomerNumber = NormalizeOptional(customerNumber, 80, nameof(customerNumber));
        PaymentTermsDays = ValidatePaymentTerms(paymentTermsDays);
        Notes = NormalizeOptional(notes, MaxNotesLength, nameof(notes));
    }

    /// <summary>Marks the supplier inactive without deleting history.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Marks a previously inactive supplier active again.</summary>
    public void Activate() => IsActive = true;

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

    private static string? NormalizeEmail(string? email)
    {
        var normalized = NormalizeOptional(email, 254, nameof(email));
        if (normalized is null)
        {
            return null;
        }

        if (!MailAddress.TryCreate(normalized, out var parsed) ||
            !string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The e-mail address is not valid.", nameof(email));
        }

        return normalized;
    }

    private static string? NormalizeWebsite(string? website)
    {
        var normalized = NormalizeOptional(website, 500, nameof(website));
        if (normalized is null)
        {
            return null;
        }

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("The website must be an absolute HTTP or HTTPS URL.", nameof(website));
        }

        return normalized;
    }

    private static string? NormalizeCountryCode(string? countryCode)
    {
        var normalized = NormalizeOptional(countryCode, 2, nameof(countryCode))?.ToUpperInvariant();
        if (normalized is null)
        {
            return null;
        }

        if (normalized.Length != 2 || normalized.Any(character => !char.IsAsciiLetterUpper(character)))
        {
            throw new ArgumentException("The country code must contain exactly two letters.", nameof(countryCode));
        }

        return normalized;
    }

    private static int? ValidatePaymentTerms(int? paymentTermsDays)
    {
        if (paymentTermsDays is < 0 or > 365)
        {
            throw new ArgumentOutOfRangeException(
                nameof(paymentTermsDays), paymentTermsDays,
                "Payment terms must be between 0 and 365 days.");
        }

        return paymentTermsDays;
    }
}

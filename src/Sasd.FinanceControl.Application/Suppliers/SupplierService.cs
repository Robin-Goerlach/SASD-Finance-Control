using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Suppliers;

/// <summary>
/// Coordinates supplier master-data use cases independently from WinForms and
/// from the concrete SQLite implementation.
/// </summary>
public sealed class SupplierService
{
    private readonly ISupplierRepository _repository;

    /// <summary>Initializes the service.</summary>
    public SupplierService(ISupplierRepository repository)
    {
        _repository = repository;
    }

    /// <summary>Creates a supplier and assigns the next SASD supplier number.</summary>
    public async Task<SupplierDetails> CreateAsync(
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Number reservation is intentionally delegated to persistence so the
        // operation can be atomic even when future versions become multi-user.
        var supplierNumber = await _repository
            .ReserveNextSupplierNumberAsync(cancellationToken)
            .ConfigureAwait(false);

        var supplier = Supplier.Create(
            supplierNumber,
            request.SupplierName,
            request.SupplierType,
            request.ContactPerson,
            request.Email,
            request.Phone,
            request.Website,
            request.Street,
            request.PostalCode,
            request.City,
            request.CountryCode,
            request.TaxId,
            request.CustomerNumber,
            request.PaymentTermsDays,
            request.Notes);

        await _repository.AddAsync(supplier, cancellationToken).ConfigureAwait(false);
        return ToDetails(supplier);
    }

    /// <summary>Updates supplier master data while preserving its supplier number.</summary>
    public async Task<SupplierDetails> UpdateAsync(
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var supplier = await GetRequiredAsync(request.Id, cancellationToken).ConfigureAwait(false);

        supplier.Update(
            request.SupplierName,
            request.SupplierType,
            request.ContactPerson,
            request.Email,
            request.Phone,
            request.Website,
            request.Street,
            request.PostalCode,
            request.City,
            request.CountryCode,
            request.TaxId,
            request.CustomerNumber,
            request.PaymentTermsDays,
            request.Notes);

        await _repository.UpdateAsync(supplier, cancellationToken).ConfigureAwait(false);
        return ToDetails(supplier);
    }

    /// <summary>Activates or deactivates a supplier without deleting history.</summary>
    public async Task SetActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var supplier = await GetRequiredAsync(id, cancellationToken).ConfigureAwait(false);

        if (isActive)
        {
            supplier.Activate();
        }
        else
        {
            supplier.Deactivate();
        }

        await _repository.UpdateAsync(supplier, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads complete supplier details.</summary>
    public async Task<SupplierDetails> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => ToDetails(await GetRequiredAsync(id, cancellationToken).ConfigureAwait(false));

    /// <summary>Searches supplier master data for list presentation.</summary>
    public async Task<IReadOnlyList<SupplierListItem>> SearchAsync(
        string? searchText,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var suppliers = await _repository
            .SearchAsync(searchText, includeInactive, cancellationToken)
            .ConfigureAwait(false);

        return suppliers
            .Select(supplier => new SupplierListItem(
                supplier.Id,
                supplier.SupplierNumber,
                supplier.SupplierName,
                supplier.SupplierType,
                supplier.City,
                supplier.Email,
                supplier.IsActive))
            .ToArray();
    }

    private async Task<Supplier> GetRequiredAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A supplier id is required.", nameof(id));
        }

        return await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Der ausgewählte Lieferant wurde nicht gefunden.");
    }

    private static SupplierDetails ToDetails(Supplier supplier)
        => new(
            supplier.Id,
            supplier.SupplierNumber,
            supplier.SupplierName,
            supplier.SupplierType,
            supplier.ContactPerson,
            supplier.Email,
            supplier.Phone,
            supplier.Website,
            supplier.Street,
            supplier.PostalCode,
            supplier.City,
            supplier.CountryCode,
            supplier.TaxId,
            supplier.CustomerNumber,
            supplier.PaymentTermsDays,
            supplier.Notes,
            supplier.IsActive);
}

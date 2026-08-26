using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Application.Payments;

/// <summary>
/// Coordinates Milestone 5 payment clarification without mutating imported bank
/// transactions.
/// </summary>
public sealed class PaymentAssignmentService
{
    private readonly IPaymentAssignmentRepository _repository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the payment-assignment application service.</summary>
    public PaymentAssignmentService(
        IPaymentAssignmentRepository repository,
        ISupplierRepository supplierRepository,
        ICategoryRepository categoryRepository,
        IApplicationClock clock)
    {
        _repository = repository;
        _supplierRepository = supplierRepository;
        _categoryRepository = categoryRepository;
        _clock = clock;
    }

    /// <summary>Loads one transaction and its current clarification state.</summary>
    public async Task<PaymentAssignmentDetails> GetAsync(
        int bankTransactionId,
        CancellationToken cancellationToken = default)
    {
        ValidateTransactionId(bankTransactionId);
        return await _repository.GetDetailsAsync(bankTransactionId, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Banktransaktion wurde nicht gefunden.");
    }

    /// <summary>Searches transactions that can be classified or reviewed.</summary>
    public Task<IReadOnlyList<PaymentAssignmentListItem>> SearchAsync(
        PaymentAssignmentSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        if (criteria.From is DateOnly from && criteria.To is DateOnly to && from > to)
        {
            throw new ArgumentException("Das Von-Datum darf nicht nach dem Bis-Datum liegen.", nameof(criteria));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Direction))
        {
            var direction = criteria.Direction.Trim().ToLowerInvariant();
            if (direction is not ("debit" or "credit"))
            {
                throw new ArgumentException("Direction must be 'debit' or 'credit'.", nameof(criteria));
            }
        }

        return _repository.SearchAsync(criteria, cancellationToken);
    }

    /// <summary>
    /// Creates or changes the interpretation of one imported payment.
    /// </summary>
    /// <remarks>
    /// Inactive master data may remain on an existing historical assignment,
    /// but cannot be selected for a new/different assignment. This preserves
    /// history while preventing new business from using deactivated records.
    /// </remarks>
    public async Task<PaymentAssignmentDetails> SaveAsync(
        SavePaymentAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateTransactionId(request.BankTransactionId);

        // Reading details first verifies that the immutable source transaction
        // really exists before we create any mutable classification row.
        _ = await GetAsync(request.BankTransactionId, cancellationToken).ConfigureAwait(false);
        var existing = await _repository
            .GetByTransactionIdAsync(request.BankTransactionId, cancellationToken)
            .ConfigureAwait(false);

        await ValidateSupplierAsync(request.SupplierId, existing, cancellationToken).ConfigureAwait(false);
        await ValidateCategoryAsync(request.CategoryId, existing, cancellationToken).ConfigureAwait(false);

        var now = _clock.UtcNow;
        var assignment = existing ?? PaymentAssignment.Create(
            request.BankTransactionId,
            request.SupplierId,
            request.CategoryId,
            request.ResolutionStatus,
            request.Note,
            now);

        if (existing is not null)
        {
            assignment.Update(
                request.SupplierId,
                request.CategoryId,
                request.ResolutionStatus,
                request.Note,
                now);
        }

        await _repository.UpsertAsync(assignment, cancellationToken).ConfigureAwait(false);
        return await GetAsync(request.BankTransactionId, cancellationToken).ConfigureAwait(false);
    }

    private async Task ValidateSupplierAsync(
        Guid? supplierId,
        PaymentAssignment? existing,
        CancellationToken cancellationToken)
    {
        if (supplierId is null)
        {
            return;
        }

        if (supplierId == Guid.Empty)
        {
            throw new ArgumentException("Eine gültige Lieferanten-ID ist erforderlich.", nameof(supplierId));
        }

        var supplier = await _supplierRepository.GetByIdAsync(supplierId.Value, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Der ausgewählte Lieferant wurde nicht gefunden.");

        if (!supplier.IsActive && existing?.SupplierId != supplier.Id)
        {
            throw new InvalidOperationException(
                "Ein deaktivierter Lieferant kann keiner neuen Zahlung zugeordnet werden.");
        }
    }

    private async Task ValidateCategoryAsync(
        Guid? categoryId,
        PaymentAssignment? existing,
        CancellationToken cancellationToken)
    {
        if (categoryId is null)
        {
            return;
        }

        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Eine gültige Kategorie-ID ist erforderlich.", nameof(categoryId));
        }

        var category = await _categoryRepository.GetByIdAsync(categoryId.Value, cancellationToken).ConfigureAwait(false)
            ?? throw new MasterDataNotFoundException("Die ausgewählte Kategorie wurde nicht gefunden.");

        if (!category.IsActive && existing?.CategoryId != category.Id)
        {
            throw new InvalidOperationException(
                "Eine deaktivierte Kategorie kann keiner neuen Zahlung zugeordnet werden.");
        }
    }

    private static void ValidateTransactionId(int bankTransactionId)
    {
        if (bankTransactionId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bankTransactionId),
                "A persisted bank-transaction id greater than zero is required.");
        }
    }
}

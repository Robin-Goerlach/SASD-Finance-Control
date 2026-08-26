using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite implementation of <see cref="ISupplierRepository"/>.</summary>
public sealed class SqliteSupplierRepository : ISupplierRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the repository.</summary>
    public SqliteSupplierRepository(SqliteConnectionFactory connectionFactory, IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<string> ReserveNextSupplierNumberAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO number_sequences (sequence_name, current_value)
            VALUES ('supplier', 1)
            ON CONFLICT(sequence_name)
            DO UPDATE SET current_value = current_value + 1
            RETURNING current_value;
            """;

        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        var sequence = Convert.ToInt64(scalar, System.Globalization.CultureInfo.InvariantCulture);
        return $"SUP-{sequence:000000}";
    }

    /// <inheritdoc />
    public async Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(supplier);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO suppliers (
                id, supplier_number, supplier_name, supplier_type, contact_person,
                email, phone, website, street, postal_code, city, country_code,
                tax_id, customer_number, payment_terms_days, notes, is_active,
                created_at_utc, updated_at_utc)
            VALUES (
                $id, $supplierNumber, $supplierName, $supplierType, $contactPerson,
                $email, $phone, $website, $street, $postalCode, $city, $countryCode,
                $taxId, $customerNumber, $paymentTermsDays, $notes, $isActive,
                $createdAtUtc, $updatedAtUtc);
            """;

        AddParameters(command, supplier);
        var now = _clock.UtcNow.ToString("O");
        command.Parameters.AddWithValue("$createdAtUtc", now);
        command.Parameters.AddWithValue("$updatedAtUtc", now);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            throw new DuplicateMasterDataException(
                "Die Lieferantennummer ist bereits vergeben.", exception);
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Supplier supplier, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(supplier);
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE suppliers
            SET supplier_name = $supplierName,
                supplier_type = $supplierType,
                contact_person = $contactPerson,
                email = $email,
                phone = $phone,
                website = $website,
                street = $street,
                postal_code = $postalCode,
                city = $city,
                country_code = $countryCode,
                tax_id = $taxId,
                customer_number = $customerNumber,
                payment_terms_days = $paymentTermsDays,
                notes = $notes,
                is_active = $isActive,
                updated_at_utc = $updatedAtUtc
            WHERE id = $id;
            """;

        AddParameters(command, supplier);
        command.Parameters.AddWithValue("$updatedAtUtc", _clock.UtcNow.ToString("O"));

        var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affected != 1)
        {
            throw new MasterDataNotFoundException("Der Lieferant wurde beim Speichern nicht gefunden.");
        }
    }

    /// <inheritdoc />
    public async Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SupplierSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
            ? ReadSupplier(reader)
            : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Supplier>> SearchAsync(
        string? searchText,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var command = connection.CreateCommand();

        var conditions = new List<string>();
        if (!includeInactive)
        {
            conditions.Add("is_active = 1");
        }

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            conditions.Add(
                "(supplier_number LIKE $search COLLATE NOCASE " +
                "OR supplier_name LIKE $search COLLATE NOCASE " +
                "OR supplier_type LIKE $search COLLATE NOCASE " +
                "OR contact_person LIKE $search COLLATE NOCASE " +
                "OR email LIKE $search COLLATE NOCASE " +
                "OR city LIKE $search COLLATE NOCASE)");
            command.Parameters.AddWithValue("$search", $"%{searchText.Trim()}%");
        }

        command.CommandText = SupplierSelect +
            (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions)) +
            " ORDER BY supplier_name COLLATE NOCASE, supplier_number COLLATE NOCASE;";

        var results = new List<Supplier>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            results.Add(ReadSupplier(reader));
        }

        return results;
    }

    private const string SupplierSelect =
        """
        SELECT id, supplier_number, supplier_name, supplier_type, contact_person,
               email, phone, website, street, postal_code, city, country_code,
               tax_id, customer_number, payment_terms_days, notes, is_active
        FROM suppliers
        """;

    private static void AddParameters(SqliteCommand command, Supplier supplier)
    {
        command.Parameters.AddWithValue("$id", supplier.Id.ToString("D"));
        command.Parameters.AddWithValue("$supplierNumber", supplier.SupplierNumber);
        command.Parameters.AddWithValue("$supplierName", supplier.SupplierName);
        command.Parameters.AddWithValue("$supplierType", supplier.SupplierType);
        AddNullable(command, "$contactPerson", supplier.ContactPerson);
        AddNullable(command, "$email", supplier.Email);
        AddNullable(command, "$phone", supplier.Phone);
        AddNullable(command, "$website", supplier.Website);
        AddNullable(command, "$street", supplier.Street);
        AddNullable(command, "$postalCode", supplier.PostalCode);
        AddNullable(command, "$city", supplier.City);
        AddNullable(command, "$countryCode", supplier.CountryCode);
        AddNullable(command, "$taxId", supplier.TaxId);
        AddNullable(command, "$customerNumber", supplier.CustomerNumber);
        command.Parameters.AddWithValue("$paymentTermsDays", (object?)supplier.PaymentTermsDays ?? DBNull.Value);
        AddNullable(command, "$notes", supplier.Notes);
        command.Parameters.AddWithValue("$isActive", supplier.IsActive ? 1 : 0);
    }

    private static Supplier ReadSupplier(SqliteDataReader reader)
        => Supplier.Restore(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            ReadNullableString(reader, 4),
            ReadNullableString(reader, 5),
            ReadNullableString(reader, 6),
            ReadNullableString(reader, 7),
            ReadNullableString(reader, 8),
            ReadNullableString(reader, 9),
            ReadNullableString(reader, 10),
            ReadNullableString(reader, 11),
            ReadNullableString(reader, 12),
            ReadNullableString(reader, 13),
            reader.IsDBNull(14) ? null : reader.GetInt32(14),
            ReadNullableString(reader, 15),
            reader.GetInt32(16) == 1);

    private static string? ReadNullableString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static void AddNullable(SqliteCommand command, string name, string? value)
        => command.Parameters.AddWithValue(name, (object?)value ?? DBNull.Value);
}

using System.Globalization;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Assets;
using Sasd.FinanceControl.Application.Common;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite persistence for the operational asset register.</summary>
public sealed class SqliteAssetRepository : IAssetRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    public SqliteAssetRepository(SqliteConnectionFactory connectionFactory, IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    public async Task<string> ReserveNextAssetNumberAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var ensure = connection.CreateCommand();
            ensure.Transaction = transaction;
            ensure.CommandText = "INSERT OR IGNORE INTO number_sequences(sequence_name, current_value) VALUES ('asset', 0);";
            await ensure.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            await using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE number_sequences SET current_value = current_value + 1 WHERE sequence_name = 'asset' RETURNING current_value;";
            var value = Convert.ToInt64(await update.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return $"AST-{value:000000}";
        }
        catch
        {
            await SafeRollbackAsync(transaction, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }

    public async Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO assets
                (id, asset_number, name, status, manufacturer, model, serial_number, inventory_tag, location,
                 responsible_party, acquisition_date, acquisition_net_value_decimal, warranty_end_date,
                 source_purchase_order_line_id, notes, created_at_utc, updated_at_utc)
            VALUES ($id, $number, $name, $status, $manufacturer, $model, $serial, $tag, $location,
                    $responsible, $acquisitionDate, $acquisitionValue, $warrantyEnd, $sourceLine, $notes, $created, $updated);
            """;
        AddParameters(command, asset, includeIdentity: true);
        try { await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        { throw new DuplicateMasterDataException("Assetnummer, Inventarkennzeichen oder Seriennummer ist bereits vergeben bzw. die Herkunft ist ungültig.", ex); }
    }

    public async Task UpdateAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE assets SET name=$name, status=$status, manufacturer=$manufacturer, model=$model,
                serial_number=$serial, inventory_tag=$tag, location=$location, responsible_party=$responsible,
                acquisition_date=$acquisitionDate, acquisition_net_value_decimal=$acquisitionValue,
                warranty_end_date=$warrantyEnd, notes=$notes, updated_at_utc=$updated
            WHERE id=$id;
            """;
        AddParameters(command, asset, includeIdentity: false);
        try
        {
            if (await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                throw new MasterDataNotFoundException("Das Asset wurde beim Speichern nicht gefunden.");
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        { throw new DuplicateMasterDataException("Inventarkennzeichen oder Seriennummer ist bereits vergeben.", ex); }
    }

    public async Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SelectColumns + " WHERE id=$id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadAsset(reader) : null;
    }

    public async Task<IReadOnlyList<Asset>> SearchAsync(AssetSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var sql = SelectColumns + " WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            sql += " AND (asset_number LIKE $search COLLATE NOCASE OR name LIKE $search COLLATE NOCASE OR IFNULL(manufacturer,'') LIKE $search COLLATE NOCASE OR IFNULL(model,'') LIKE $search COLLATE NOCASE OR IFNULL(serial_number,'') LIKE $search COLLATE NOCASE OR IFNULL(inventory_tag,'') LIKE $search COLLATE NOCASE OR IFNULL(location,'') LIKE $search COLLATE NOCASE)";
            command.Parameters.AddWithValue("$search", "%" + criteria.SearchText.Trim() + "%");
        }
        if (criteria.Status is AssetStatus status)
        {
            sql += " AND status=$status";
            command.Parameters.AddWithValue("$status", ToDatabaseStatus(status));
        }
        if (!criteria.IncludeRetired)
            sql += " AND status NOT IN ('retired','disposed','lost')";
        command.CommandText = sql + " ORDER BY asset_number COLLATE NOCASE;";
        var result = new List<Asset>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) result.Add(ReadAsset(reader));
        return result;
    }

    public async Task<AssetSourceDetails?> GetSourceDetailsAsync(Guid purchaseOrderLineId, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SourceSelect + " WHERE poi.id=$id AND poi.asset_candidate=1;";
        command.Parameters.AddWithValue("$id", purchaseOrderLineId.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadSource(reader) : null;
    }

    public async Task<IReadOnlyList<AssetSourceCandidate>> SearchSourceCandidatesAsync(string? searchText, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var sql = SourceSelect + " WHERE poi.asset_candidate=1 AND po.status <> 'cancelled'";
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            sql += " AND (po.order_number LIKE $search COLLATE NOCASE OR poi.item_name LIKE $search COLLATE NOCASE OR s.supplier_name LIKE $search COLLATE NOCASE OR s.supplier_number LIKE $search COLLATE NOCASE)";
            command.Parameters.AddWithValue("$search", "%" + searchText.Trim() + "%");
        }
        command.CommandText = sql + " ORDER BY po.order_date DESC, po.order_number DESC, poi.position;";
        var result = new List<AssetSourceCandidate>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var source = ReadSource(reader);
            result.Add(new AssetSourceCandidate(source.PurchaseOrderLineId, source.PurchaseOrderId, source.OrderNumber,
                source.ItemName, source.SupplierNumber, source.SupplierName, source.OrderDate, source.LineNetAmount, source.CurrencyCode));
        }
        return result;
    }

    private const string SelectColumns =
        "SELECT id, asset_number, name, status, manufacturer, model, serial_number, inventory_tag, location, responsible_party, acquisition_date, acquisition_net_value_decimal, warranty_end_date, source_purchase_order_line_id, notes FROM assets";
    private const string SourceSelect =
        "SELECT poi.id, po.id, po.order_number, poi.item_name, s.supplier_number, s.supplier_name, po.order_date, poi.net_amount_decimal, po.currency_code FROM purchase_order_items poi JOIN purchase_orders po ON po.id=poi.purchase_order_id JOIN suppliers s ON s.id=po.supplier_id";

    private void AddParameters(SqliteCommand command, Asset asset, bool includeIdentity)
    {
        command.Parameters.AddWithValue("$id", asset.Id.ToString("D"));
        if (includeIdentity) command.Parameters.AddWithValue("$number", asset.AssetNumber);
        command.Parameters.AddWithValue("$name", asset.Name);
        command.Parameters.AddWithValue("$status", ToDatabaseStatus(asset.Status));
        AddNullable(command, "$manufacturer", asset.Manufacturer); AddNullable(command, "$model", asset.Model);
        AddNullable(command, "$serial", asset.SerialNumber); AddNullable(command, "$tag", asset.InventoryTag);
        AddNullable(command, "$location", asset.Location); AddNullable(command, "$responsible", asset.ResponsibleParty);
        AddNullable(command, "$acquisitionDate", asset.AcquisitionDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        AddNullable(command, "$acquisitionValue", asset.AcquisitionNetValue?.ToString("G29", CultureInfo.InvariantCulture));
        AddNullable(command, "$warrantyEnd", asset.WarrantyEndDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        if (includeIdentity) AddNullable(command, "$sourceLine", asset.SourcePurchaseOrderLineId?.ToString("D"));
        AddNullable(command, "$notes", asset.Notes);
        var now = _clock.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        if (includeIdentity) command.Parameters.AddWithValue("$created", now);
        command.Parameters.AddWithValue("$updated", now);
    }

    private static Asset ReadAsset(SqliteDataReader r) => Asset.Restore(Guid.Parse(r.GetString(0)), r.GetString(1), r.GetString(2), ParseStatus(r.GetString(3)),
        N(r,4), N(r,5), N(r,6), N(r,7), N(r,8), N(r,9), D(r,10), M(r,11), D(r,12), r.IsDBNull(13)?null:Guid.Parse(r.GetString(13)), N(r,14));
    private static AssetSourceDetails ReadSource(SqliteDataReader r) => new(Guid.Parse(r.GetString(0)), Guid.Parse(r.GetString(1)), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5), DateOnly.ParseExact(r.GetString(6), "yyyy-MM-dd", CultureInfo.InvariantCulture), decimal.Parse(r.GetString(7), CultureInfo.InvariantCulture), r.GetString(8));
    private static string? N(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
    private static DateOnly? D(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : DateOnly.ParseExact(r.GetString(i), "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static decimal? M(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : decimal.Parse(r.GetString(i), CultureInfo.InvariantCulture);
    private static void AddNullable(SqliteCommand c, string n, string? v) => c.Parameters.AddWithValue(n, (object?)v ?? DBNull.Value);
    private static string ToDatabaseStatus(AssetStatus s) => s switch { AssetStatus.Planned=>"planned", AssetStatus.InUse=>"in_use", AssetStatus.InStorage=>"in_storage", AssetStatus.Maintenance=>"maintenance", AssetStatus.Retired=>"retired", AssetStatus.Disposed=>"disposed", AssetStatus.Lost=>"lost", _=>throw new ArgumentOutOfRangeException(nameof(s)) };
    private static AssetStatus ParseStatus(string s) => s switch { "planned"=>AssetStatus.Planned, "in_use"=>AssetStatus.InUse, "in_storage"=>AssetStatus.InStorage, "maintenance"=>AssetStatus.Maintenance, "retired"=>AssetStatus.Retired, "disposed"=>AssetStatus.Disposed, "lost"=>AssetStatus.Lost, _=>throw new InvalidDataException($"Unknown asset status '{s}'.") };
    private static async Task SafeRollbackAsync(SqliteTransaction t, CancellationToken ct) { try { await t.RollbackAsync(ct).ConfigureAwait(false); } catch (InvalidOperationException) { } }
}

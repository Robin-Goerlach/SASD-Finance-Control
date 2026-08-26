using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.Infrastructure.Persistence.Repositories;

/// <summary>SQLite persistence for archive metadata and append-only links.</summary>
public sealed class SqliteDocumentRepository : IDocumentRepository
{
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly IApplicationClock _clock;

    /// <summary>Initializes the repository.</summary>
    public SqliteDocumentRepository(SqliteConnectionFactory connectionFactory, IApplicationClock clock)
    {
        _connectionFactory = connectionFactory;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task AddAsync(
        ArchivedDocument document,
        IReadOnlyCollection<DocumentLink> initialLinks,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(initialLinks);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var transaction = connection.BeginTransaction();
        try
        {
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText =
                    """
                    INSERT INTO documents (
                        id, document_type, original_file_name, stored_file_name,
                        mime_type, file_size, sha256_hash, storage_path,
                        document_date, source, notes, is_immutable,
                        imported_at_utc, metadata_updated_at_utc)
                    VALUES (
                        $id, $documentType, $originalFileName, $storedFileName,
                        $mimeType, $fileSize, $sha256Hash, $storagePath,
                        $documentDate, $source, $notes, $isImmutable,
                        $importedAtUtc, $metadataUpdatedAtUtc);
                    """;
                AddDocumentParameters(command, document);
                command.Parameters.AddWithValue("$metadataUpdatedAtUtc", _clock.UtcNow.ToString("O"));
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var link in initialLinks)
            {
                await InsertLinkAsync(connection, transaction, link, cancellationToken).ConfigureAwait(false);
            }

            transaction.Commit();
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
        {
            transaction.Rollback();
            throw new DuplicateDocumentContentException(document.Sha256Hash, exception);
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task UpdateMetadataAsync(
        ArchivedDocument document,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE documents
            SET document_type = $documentType,
                document_date = $documentDate,
                source = $source,
                notes = $notes,
                metadata_updated_at_utc = $metadataUpdatedAtUtc
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", document.Id.ToString("D"));
        command.Parameters.AddWithValue("$documentType", document.DocumentType.ToString());
        AddNullable(command, "$documentDate", document.DocumentDate?.ToString("yyyy-MM-dd"));
        AddNullable(command, "$source", document.Source);
        AddNullable(command, "$notes", document.Notes);
        command.Parameters.AddWithValue("$metadataUpdatedAtUtc", _clock.UtcNow.ToString("O"));

        var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        if (affected != 1)
        {
            throw new DocumentNotFoundException("Das Dokument wurde beim Speichern nicht gefunden.");
        }
    }

    /// <inheritdoc />
    public async Task<ArchivedDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = DocumentSelect + " WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadDocument(reader) : null;
    }

    /// <inheritdoc />
    public async Task<ArchivedDocument?> GetBySha256Async(
        string sha256Hash,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = DocumentSelect + " WHERE sha256_hash = $sha256Hash COLLATE NOCASE;";
        command.Parameters.AddWithValue("$sha256Hash", sha256Hash);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadDocument(reader) : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ArchivedDocument>> SearchAsync(
        DocumentSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var conditions = new List<string>();

        if (!string.IsNullOrWhiteSpace(criteria.SearchText))
        {
            conditions.Add(
                "(original_file_name LIKE $search COLLATE NOCASE " +
                "OR source LIKE $search COLLATE NOCASE " +
                "OR notes LIKE $search COLLATE NOCASE " +
                "OR sha256_hash LIKE $search COLLATE NOCASE)");
            command.Parameters.AddWithValue("$search", $"%{criteria.SearchText.Trim()}%");
        }

        if (criteria.DocumentType is DocumentType documentType)
        {
            conditions.Add("document_type = $documentType");
            command.Parameters.AddWithValue("$documentType", documentType.ToString());
        }

        if (criteria.SupplierId is Guid supplierId)
        {
            conditions.Add(
                "EXISTS (SELECT 1 FROM document_links dl " +
                "WHERE dl.document_id = documents.id " +
                "AND dl.linked_entity_type = 'Supplier' " +
                "AND dl.linked_entity_id = $supplierId)");
            command.Parameters.AddWithValue("$supplierId", supplierId.ToString("D"));
        }

        command.CommandText = DocumentSelect
            + (conditions.Count == 0 ? string.Empty : " WHERE " + string.Join(" AND ", conditions))
            + " ORDER BY COALESCE(document_date, substr(imported_at_utc, 1, 10)) DESC, original_file_name COLLATE NOCASE;";

        var result = new List<ArchivedDocument>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(ReadDocument(reader));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<bool> AddLinkIfMissingAsync(DocumentLink link, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT OR IGNORE INTO document_links (
                id, document_id, linked_entity_type, linked_entity_id, created_at_utc)
            VALUES ($id, $documentId, $targetType, $targetId, $createdAtUtc);
            """;
        AddLinkParameters(command, link);
        var affected = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return affected == 1;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentLink>> GetLinksAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT id, document_id, linked_entity_type, linked_entity_id, created_at_utc
            FROM document_links
            WHERE document_id = $documentId
            ORDER BY created_at_utc, linked_entity_type, linked_entity_id;
            """;
        command.Parameters.AddWithValue("$documentId", documentId.ToString("D"));

        var result = new List<DocumentLink>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(ReadLink(reader));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentLink>> GetLinksByTargetAsync(
        DocumentLinkTargetType targetType,
        Guid targetId,
        CancellationToken cancellationToken = default)
    {
        if (targetId == Guid.Empty)
        {
            throw new ArgumentException("A target id is required.", nameof(targetId));
        }

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT id, document_id, linked_entity_type, linked_entity_id, created_at_utc
            FROM document_links
            WHERE linked_entity_type = $targetType
              AND linked_entity_id = $targetId
            ORDER BY created_at_utc, document_id;
            """;
        command.Parameters.AddWithValue("$targetType", targetType.ToString());
        command.Parameters.AddWithValue("$targetId", targetId.ToString("D"));

        var result = new List<DocumentLink>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            result.Add(ReadLink(reader));
        }

        return result;
    }

    private const string DocumentSelect =
        """
        SELECT id, document_type, original_file_name, stored_file_name,
               mime_type, file_size, sha256_hash, storage_path,
               document_date, source, notes, is_immutable, imported_at_utc
        FROM documents
        """;

    private static void AddDocumentParameters(SqliteCommand command, ArchivedDocument document)
    {
        command.Parameters.AddWithValue("$id", document.Id.ToString("D"));
        command.Parameters.AddWithValue("$documentType", document.DocumentType.ToString());
        command.Parameters.AddWithValue("$originalFileName", document.OriginalFileName);
        command.Parameters.AddWithValue("$storedFileName", document.StoredFileName);
        command.Parameters.AddWithValue("$mimeType", document.MimeType);
        command.Parameters.AddWithValue("$fileSize", document.FileSize);
        command.Parameters.AddWithValue("$sha256Hash", document.Sha256Hash);
        command.Parameters.AddWithValue("$storagePath", document.RelativeStoragePath);
        AddNullable(command, "$documentDate", document.DocumentDate?.ToString("yyyy-MM-dd"));
        AddNullable(command, "$source", document.Source);
        AddNullable(command, "$notes", document.Notes);
        command.Parameters.AddWithValue("$isImmutable", document.IsImmutable ? 1 : 0);
        command.Parameters.AddWithValue("$importedAtUtc", document.ImportedAtUtc.ToString("O"));
    }

    private static async Task InsertLinkAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        DocumentLink link,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText =
            """
            INSERT INTO document_links (
                id, document_id, linked_entity_type, linked_entity_id, created_at_utc)
            VALUES ($id, $documentId, $targetType, $targetId, $createdAtUtc);
            """;
        AddLinkParameters(command, link);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AddLinkParameters(SqliteCommand command, DocumentLink link)
    {
        command.Parameters.AddWithValue("$id", link.Id.ToString("D"));
        command.Parameters.AddWithValue("$documentId", link.DocumentId.ToString("D"));
        command.Parameters.AddWithValue("$targetType", link.TargetType.ToString());
        command.Parameters.AddWithValue("$targetId", link.TargetId.ToString("D"));
        command.Parameters.AddWithValue("$createdAtUtc", link.CreatedAtUtc.ToString("O"));
    }

    private static ArchivedDocument ReadDocument(SqliteDataReader reader)
    {
        var documentDate = reader.IsDBNull(8)
            ? (DateOnly?)null
            : DateOnly.ParseExact(reader.GetString(8), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        return ArchivedDocument.Restore(
            Guid.Parse(reader.GetString(0)),
            Enum.Parse<DocumentType>(reader.GetString(1), ignoreCase: false),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetInt64(5),
            reader.GetString(6),
            reader.GetString(7),
            documentDate,
            ReadNullableString(reader, 9),
            ReadNullableString(reader, 10),
            reader.GetInt32(11) == 1,
            DateTimeOffset.Parse(reader.GetString(12), System.Globalization.CultureInfo.InvariantCulture));
    }

    private static DocumentLink ReadLink(SqliteDataReader reader)
        => DocumentLink.Restore(
            Guid.Parse(reader.GetString(0)),
            Guid.Parse(reader.GetString(1)),
            Enum.Parse<DocumentLinkTargetType>(reader.GetString(2), ignoreCase: false),
            Guid.Parse(reader.GetString(3)),
            DateTimeOffset.Parse(reader.GetString(4), System.Globalization.CultureInfo.InvariantCulture));

    private static string? ReadNullableString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static void AddNullable(SqliteCommand command, string name, string? value)
        => command.Parameters.AddWithValue(name, (object?)value ?? DBNull.Value);
}

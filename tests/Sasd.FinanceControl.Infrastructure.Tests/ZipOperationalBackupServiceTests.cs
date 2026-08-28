using System.IO.Compression;
using Microsoft.Extensions.Logging.Abstractions;
using Sasd.FinanceControl.Application.Operations;
using Sasd.FinanceControl.Application.Persistence;
using Sasd.FinanceControl.Application.Time;
using Sasd.FinanceControl.Infrastructure.Operations;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class ZipOperationalBackupServiceTests : IDisposable
{
    private readonly string _root;
    private readonly string _dataRoot;
    private readonly string _databasePath;
    private readonly string _documentsPath;
    private readonly string _logsPath;
    private readonly string _backupsPath;
    private readonly string _appSettingsPath;
    private readonly string _userSettingsPath;
    private readonly SqliteConnectionFactory _connectionFactory;
    private readonly FakeClock _clock = new(new DateTimeOffset(2026, 8, 27, 12, 0, 0, TimeSpan.Zero));

    public ZipOperationalBackupServiceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "SasdFinanceBackupTests", Guid.NewGuid().ToString("N"));
        _dataRoot = Path.Combine(_root, "root");
        _databasePath = Path.Combine(_dataRoot, "data", "finance-control.db");
        _documentsPath = Path.Combine(_dataRoot, "documents");
        _logsPath = Path.Combine(_dataRoot, "logs");
        _backupsPath = Path.Combine(_dataRoot, "backups");
        _appSettingsPath = Path.Combine(_root, "appsettings.json");
        _userSettingsPath = Path.Combine(_dataRoot, "appsettings.User.json");

        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
        Directory.CreateDirectory(_documentsPath);
        Directory.CreateDirectory(_logsPath);
        Directory.CreateDirectory(_backupsPath);
        File.WriteAllText(_appSettingsPath, "{\"FinanceControl\":{}}");
        File.WriteAllText(_userSettingsPath, "{\"FinanceControl\":{\"EnvironmentName\":\"Test\"}}");
        _connectionFactory = new SqliteConnectionFactory(_databasePath);
    }

    [Fact]
    public async Task CreateAndVerifyBackup_UsesConsistentDatabaseSnapshotAndHashedPayload()
    {
        await CreateInitializer().InitializeAsync();
        File.WriteAllText(Path.Combine(_documentsPath, "document.bin"), "immutable-document-content");
        File.WriteAllText(Path.Combine(_logsPath, "finance-control-test.jsonl"), "{\"event\":\"test\"}\n");

        var service = CreateService();
        var created = await service.CreateBackupAsync(new BackupCreationOptions(IncludeLogs: true, RetentionCount: 10));

        Assert.True(File.Exists(created.Archive.FullPath));
        Assert.True(created.IncludedFileCount >= 5);
        Assert.True(created.UncompressedBytes > 0);

        var verification = await service.VerifyBackupAsync(created.Archive.FullPath);
        Assert.True(verification.IsValid, string.Join(Environment.NewLine, verification.Errors));
        Assert.Equal(created.IncludedFileCount, verification.VerifiedFileCount);
        Assert.True(verification.CreatedAtUtc.HasValue);
        Assert.Equal(_clock.UtcNow, verification.CreatedAtUtc.Value);

        using var archive = ZipFile.OpenRead(created.Archive.FullPath);
        Assert.NotNull(archive.GetEntry("manifest.json"));
        Assert.NotNull(archive.GetEntry("database/finance-control.db"));
        Assert.NotNull(archive.GetEntry("documents/document.bin"));
        Assert.NotNull(archive.GetEntry("configuration/appsettings.json"));
        Assert.NotNull(archive.GetEntry("configuration/appsettings.User.json"));
        Assert.NotNull(archive.GetEntry("logs/finance-control-test.jsonl"));
    }

    [Fact]
    public async Task CreateBackup_WithoutLogs_OmitsLogPayload()
    {
        await CreateInitializer().InitializeAsync();
        File.WriteAllText(Path.Combine(_logsPath, "finance-control-test.jsonl"), "log");

        var service = CreateService();
        var created = await service.CreateBackupAsync(new BackupCreationOptions(IncludeLogs: false, RetentionCount: 10));

        using var archive = ZipFile.OpenRead(created.Archive.FullPath);
        Assert.Null(archive.GetEntry("logs/finance-control-test.jsonl"));
        Assert.True((await service.VerifyBackupAsync(created.Archive.FullPath)).IsValid);
    }

    [Fact]
    public async Task VerifyBackup_WhenPayloadWasChanged_FailsSha256Validation()
    {
        await CreateInitializer().InitializeAsync();
        File.WriteAllText(Path.Combine(_documentsPath, "document.bin"), "original");

        var service = CreateService();
        var created = await service.CreateBackupAsync(new BackupCreationOptions(false, 10));

        using (var archive = ZipFile.Open(created.Archive.FullPath, ZipArchiveMode.Update))
        {
            var existing = archive.GetEntry("documents/document.bin")
                ?? throw new InvalidOperationException("Test backup did not contain the expected document entry.");
            existing.Delete();
            var replacement = archive.CreateEntry("documents/document.bin");
            await using var writer = new StreamWriter(replacement.Open());
            await writer.WriteAsync("tampered");
        }

        var verification = await service.VerifyBackupAsync(created.Archive.FullPath);
        Assert.False(verification.IsValid);
        Assert.Contains(verification.Errors, error => error.Contains("SHA-256", StringComparison.OrdinalIgnoreCase)
            || error.Contains("Längenabweichung", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CreateBackup_AppliesRetentionOnlyAfterSuccessfulPublication()
    {
        await CreateInitializer().InitializeAsync();
        var service = CreateService();

        var first = await service.CreateBackupAsync(new BackupCreationOptions(false, 2));
        _clock.UtcNow = _clock.UtcNow.AddSeconds(1);
        var second = await service.CreateBackupAsync(new BackupCreationOptions(false, 2));
        _clock.UtcNow = _clock.UtcNow.AddSeconds(1);
        var third = await service.CreateBackupAsync(new BackupCreationOptions(false, 2));

        var backups = await service.GetBackupsAsync();
        Assert.Equal(2, backups.Count);
        Assert.False(File.Exists(first.Archive.FullPath));
        Assert.True(File.Exists(second.Archive.FullPath));
        Assert.True(File.Exists(third.Archive.FullPath));
        Assert.Equal(1, third.DeletedByRetention);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private IDatabaseInitializer CreateInitializer()
        => new SqliteDatabaseInitializer(
            _connectionFactory,
            _clock,
            NullLogger<SqliteDatabaseInitializer>.Instance);

    private ZipOperationalBackupService CreateService()
        => new(
            new OperationalBackupPaths(
                _dataRoot,
                _databasePath,
                _documentsPath,
                _logsPath,
                _backupsPath,
                _appSettingsPath,
                _userSettingsPath),
            _connectionFactory,
            _clock,
            NullLogger<ZipOperationalBackupService>.Instance);

    private sealed class FakeClock : IApplicationClock
    {
        public FakeClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; set; }
    }
}

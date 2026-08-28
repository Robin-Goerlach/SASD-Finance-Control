using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Data.Sqlite;
using Sasd.FinanceControl.Application.Assets;
using Sasd.FinanceControl.Domain.Entities;
using Sasd.FinanceControl.Infrastructure.Persistence;
using Sasd.FinanceControl.Infrastructure.Persistence.Repositories;
using Sasd.FinanceControl.Infrastructure.Time;
using Xunit;

namespace Sasd.FinanceControl.Infrastructure.Tests;

public sealed class SqliteAssetPersistenceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "sasd-finance-asset-tests", Guid.NewGuid().ToString("N"));
    private readonly string _db;

    public SqliteAssetPersistenceTests()
    {
        Directory.CreateDirectory(_directory);
        _db = Path.Combine(_directory, "test.db");
        var factory = new SqliteConnectionFactory(_db);
        new SqliteDatabaseInitializer(factory, new SystemApplicationClock(), NullLogger<SqliteDatabaseInitializer>.Instance)
            .InitializeAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task AddAndRead_AssetWithPurchaseOrderSource_RoundTrips()
    {
        var factory = new SqliteConnectionFactory(_db);
        var supplierId = Guid.NewGuid(); var orderId = Guid.NewGuid(); var lineId = Guid.NewGuid();
        await SeedSourceAsync(factory, supplierId, orderId, lineId);
        var repo = new SqliteAssetRepository(factory, new SystemApplicationClock());
        var asset = Asset.Create(await repo.ReserveNextAssetNumberAsync(), "Notebook", AssetStatus.InUse, "Lenovo", "T14", "SER-1", "INV-1", "Darmstadt", "IT", new DateOnly(2026,8,27), 1000m, null, lineId, null);
        await repo.AddAsync(asset);
        var loaded = await repo.GetByIdAsync(asset.Id);
        Assert.NotNull(loaded); Assert.Equal("AST-000001", loaded.AssetNumber); Assert.Equal(lineId, loaded.SourcePurchaseOrderLineId);
        Assert.NotNull(await repo.GetSourceDetailsAsync(lineId));
    }

    [Fact]
    public async Task DuplicateInventoryTag_IsRejectedByDatabase()
    {
        var factory = new SqliteConnectionFactory(_db); var repo = new SqliteAssetRepository(factory, new SystemApplicationClock());
        await repo.AddAsync(Asset.Create(await repo.ReserveNextAssetNumberAsync(), "A", AssetStatus.InUse, null,null,null,"TAG-1",null,null,null,null,null,null,null));
        await Assert.ThrowsAsync<Sasd.FinanceControl.Application.Common.DuplicateMasterDataException>(() => repo.AddAsync(Asset.Create("AST-999999", "B", AssetStatus.InUse, null,null,null,"tag-1",null,null,null,null,null,null,null)));
    }

    [Fact]
    public async Task ReferencedPurchaseOrderLine_AllowsPositionOnlyButRejectsContentChange()
    {
        var factory = new SqliteConnectionFactory(_db); var supplierId=Guid.NewGuid(); var orderId=Guid.NewGuid(); var lineId=Guid.NewGuid(); await SeedSourceAsync(factory,supplierId,orderId,lineId);
        var repo=new SqliteAssetRepository(factory,new SystemApplicationClock()); await repo.AddAsync(Asset.Create("AST-000001","Laptop",AssetStatus.InUse,null,null,null,null,null,null,null,null,null,lineId,null));
        await using var c=await factory.CreateOpenConnectionAsync();
        await using(var move=c.CreateCommand()){move.CommandText="UPDATE purchase_order_items SET position=2 WHERE id=$id";move.Parameters.AddWithValue("$id",lineId.ToString("D"));Assert.Equal(1,await move.ExecuteNonQueryAsync());}
        await using var change=c.CreateCommand(); change.CommandText="UPDATE purchase_order_items SET item_name='Changed' WHERE id=$id";change.Parameters.AddWithValue("$id",lineId.ToString("D"));await Assert.ThrowsAsync<SqliteException>(()=>change.ExecuteNonQueryAsync());
    }

    private static async Task SeedSourceAsync(SqliteConnectionFactory factory, Guid supplierId, Guid orderId, Guid lineId)
    {
        await using var c=await factory.CreateOpenConnectionAsync();
        await using var cmd=c.CreateCommand(); cmd.CommandText="""
            INSERT INTO suppliers(id,supplier_number,supplier_name,supplier_type,country_code,is_active,created_at_utc,updated_at_utc)
            VALUES($sid,'SUP-X','Supplier','Company','DE',1,'2026-08-01T00:00:00Z','2026-08-01T00:00:00Z');
            INSERT INTO purchase_orders(id,order_number,supplier_id,order_date,status,currency_code,total_net_decimal,total_tax_decimal,total_gross_decimal,created_at_utc,updated_at_utc)
            VALUES($oid,'PO-X',$sid,'2026-08-01','ordered','EUR','1000','190','1190','2026-08-01T00:00:00Z','2026-08-01T00:00:00Z');
            INSERT INTO purchase_order_items(id,purchase_order_id,position,item_name,quantity_decimal,unit_price_net_decimal,tax_rate_percent_decimal,asset_candidate,inventory_candidate,net_amount_decimal,tax_amount_decimal,gross_amount_decimal)
            VALUES($lid,$oid,1,'Laptop','1','1000','19',1,0,'1000','190','1190');
            """; cmd.Parameters.AddWithValue("$sid",supplierId.ToString("D"));cmd.Parameters.AddWithValue("$oid",orderId.ToString("D"));cmd.Parameters.AddWithValue("$lid",lineId.ToString("D")); await cmd.ExecuteNonQueryAsync();
    }
    public void Dispose(){try{Directory.Delete(_directory,true);}catch{}}
}

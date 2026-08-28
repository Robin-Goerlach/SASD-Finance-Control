using Sasd.FinanceControl.Domain.Entities;
using Xunit;
namespace Sasd.FinanceControl.Domain.Tests;
public sealed class AssetTests
{
    [Fact] public void Create_NormalizesAndPreservesProvenance(){var source=Guid.NewGuid();var a=Asset.Create("AST-000001","Notebook",AssetStatus.InUse," Lenovo ","T14",null," INV-1 ","Darmstadt",null,new DateOnly(2026,8,27),1200m,new DateOnly(2029,8,27),source,null);Assert.Equal("Lenovo",a.Manufacturer);Assert.Equal("INV-1",a.InventoryTag);Assert.Equal(source,a.SourcePurchaseOrderLineId);}
    [Fact] public void Update_DoesNotExposeOriginMutation(){var source=Guid.NewGuid();var a=Asset.Create("AST-000001","Notebook",AssetStatus.Planned,null,null,null,null,null,null,null,null,null,source,null);a.Update("Notebook neu",AssetStatus.InUse,null,null,null,null,null,null,null,null,null,null);Assert.Equal(source,a.SourcePurchaseOrderLineId);Assert.Equal(AssetStatus.InUse,a.Status);}
    [Fact] public void Create_WarrantyBeforeAcquisition_IsRejected(){Assert.Throws<ArgumentException>(()=>Asset.Create("AST-000001","X",AssetStatus.InUse,null,null,null,null,null,null,new DateOnly(2026,8,27),10m,new DateOnly(2026,8,26),null,null));}
    [Fact] public void Create_NegativeValue_IsRejected(){Assert.Throws<ArgumentOutOfRangeException>(()=>Asset.Create("AST-000001","X",AssetStatus.InUse,null,null,null,null,null,null,null,-1m,null,null,null));}
}

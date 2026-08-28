using Sasd.FinanceControl.Application.Operations;
using Xunit;

namespace Sasd.FinanceControl.Application.Tests;

public sealed class OperationalBackupModelsTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    [InlineData(1000)]
    public void BackupCreationOptions_ValidRetention_DoesNotThrow(int retentionCount)
    {
        var options = new BackupCreationOptions(IncludeLogs: true, RetentionCount: retentionCount);

        var exception = Record.Exception(options.Validate);

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void BackupCreationOptions_InvalidRetention_Throws(int retentionCount)
    {
        var options = new BackupCreationOptions(IncludeLogs: false, RetentionCount: retentionCount);

        Assert.Throws<ArgumentOutOfRangeException>(options.Validate);
    }
}

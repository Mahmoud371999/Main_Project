using EPassportReader.Domain.SmartCard;
using EPassportReader.Infrastructure.Configuration;
using EPassportReader.Infrastructure.SmartCard;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EPassportReader.UnitTests.Infrastructure;

public sealed class JsonFileReaderSettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "epassport-tests-" + Guid.NewGuid().ToString("N"));

    private string FilePath => Path.Combine(_directory, "nested", "reader-settings.json");

    private JsonFileReaderSettingsStore CreateStore() =>
        new(FilePath, NullLogger<JsonFileReaderSettingsStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void MissingFile_MeansNoSelection()
    {
        Assert.Equal(ReaderSelection.None, CreateStore().Current);
    }

    [Fact]
    public void Update_PersistsAcrossInstances_AndCreatesTheFolder()
    {
        CreateStore().Update(new ReaderSelection("COM9", "DESKO Reader 0"));

        ReaderSelection reloaded = CreateStore().Current;

        Assert.Equal(new ReaderSelection("COM9", "DESKO Reader 0"), reloaded);
    }

    [Fact]
    public void Update_WithNulls_ClearsThePersistedSelection()
    {
        var store = CreateStore();
        store.Update(new ReaderSelection("COM9", null));
        store.Update(ReaderSelection.None);

        Assert.Equal(ReaderSelection.None, CreateStore().Current);
    }

    [Fact]
    public void CorruptFile_FallsBackToNoSelection()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, "{ this is not json");

        Assert.Equal(ReaderSelection.None, CreateStore().Current);
    }
}

public class ReaderDeviceCatalogTests
{
    [Fact]
    public void SortPorts_OrdersNumerically_AndRemovesDuplicates()
    {
        var sorted = ReaderDeviceCatalog.SortPorts(new[] { "COM10", "COM2", "com2", "COM3", "" });

        Assert.Equal(new[] { "COM2", "COM3", "COM10" }, sorted);
    }
}

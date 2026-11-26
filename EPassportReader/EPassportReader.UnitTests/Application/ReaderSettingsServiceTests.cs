using EPassportReader.Application.DTOs;
using EPassportReader.Application.Interfaces;
using EPassportReader.Application.Services;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.SmartCard;
using Moq;
using Xunit;

namespace EPassportReader.UnitTests.Application;

public class ReaderSettingsServiceTests
{
    private readonly Mock<IReaderDeviceCatalog> _catalog = new();
    private readonly Mock<IReaderSettingsStore> _store = new();
    private readonly Mock<IReaderOperationGate> _gate = new();

    private readonly ReaderDevices _devices = new(
        new[] { "COM3", "COM9" },
        new[] { "DESKO Reader 0", "Other Reader 1" },
        "COM8",
        null);

    public ReaderSettingsServiceTests()
    {
        _catalog.Setup(c => c.GetDevices()).Returns(_devices);
        _store.Setup(s => s.Current).Returns(ReaderSelection.None);
        _gate.Setup(g => g.TryBeginRead()).Returns(true);
    }

    private ReaderSettingsService CreateService() => new(_catalog.Object, _store.Object, _gate.Object);

    [Fact]
    public void GetSettings_ReturnsDevicesSelectionAndDefaults()
    {
        _store.Setup(s => s.Current).Returns(new ReaderSelection("COM9", null));

        ReaderSettingsDto dto = CreateService().GetSettings();

        Assert.Equal(new[] { "COM3", "COM9" }, dto.ComPorts);
        Assert.Equal(new[] { "DESKO Reader 0", "Other Reader 1" }, dto.SmartCardReaders);
        Assert.Equal("COM9", dto.Selected.ComPort);
        Assert.Null(dto.Selected.SmartCardReaderName);
        Assert.Equal("COM8", dto.Defaults.ComPort);
    }

    [Fact]
    public void Update_ValidSelection_IsSavedUsingTheCanonicalNames()
    {
        CreateService().Update(new UpdateReaderSettingsRequest { ComPort = " com9 ", SmartCardReaderName = "desko reader 0" });

        _store.Verify(s => s.Update(new ReaderSelection("COM9", "DESKO Reader 0")), Times.Once);
    }

    [Fact]
    public void Update_EmptyValues_ClearTheSelection()
    {
        CreateService().Update(new UpdateReaderSettingsRequest { ComPort = "", SmartCardReaderName = null });

        _store.Verify(s => s.Update(ReaderSelection.None), Times.Once);
    }

    [Fact]
    public void Update_UnknownComPort_ThrowsAndSavesNothing()
    {
        var ex = Assert.Throws<InvalidReaderSettingsException>(() =>
            CreateService().Update(new UpdateReaderSettingsRequest { ComPort = "COM99" }));

        Assert.Equal("INVALID_READER_SETTINGS", ex.ErrorCode);
        _store.Verify(s => s.Update(It.IsAny<ReaderSelection>()), Times.Never);
    }

    [Fact]
    public void Update_UnknownReader_ThrowsAndSavesNothing()
    {
        Assert.Throws<InvalidReaderSettingsException>(() =>
            CreateService().Update(new UpdateReaderSettingsRequest { SmartCardReaderName = "Nope" }));

        _store.Verify(s => s.Update(It.IsAny<ReaderSelection>()), Times.Never);
    }

    [Fact]
    public void WhenAReadIsInProgress_BothOperationsThrowReaderBusy_WithoutTouchingDevices()
    {
        _gate.Setup(g => g.TryBeginRead()).Returns(false);
        var service = CreateService();

        Assert.Throws<ReaderBusyException>(() => service.GetSettings());
        Assert.Throws<ReaderBusyException>(() => service.Update(new UpdateReaderSettingsRequest()));

        _catalog.Verify(c => c.GetDevices(), Times.Never);
        _gate.Verify(g => g.EndRead(), Times.Never);
    }

    [Fact]
    public void TheGateIsReleased_EvenWhenValidationFails()
    {
        Assert.Throws<InvalidReaderSettingsException>(() =>
            CreateService().Update(new UpdateReaderSettingsRequest { ComPort = "COM99" }));

        _gate.Verify(g => g.EndRead(), Times.Once);
    }
}

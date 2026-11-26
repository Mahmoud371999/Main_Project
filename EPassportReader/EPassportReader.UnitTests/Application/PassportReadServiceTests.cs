using EPassportReader.Application.Interfaces;
using EPassportReader.Application.Services;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.Mrz;
using EPassportReader.Domain.Passport;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace EPassportReader.UnitTests.Application;

public class PassportReadServiceTests
{
    private static MrzScanResult SampleMrz() => new()
    {
        Line1 = "line1",
        Line2 = "line2",
        KSeedHex = "seed",
        KPiHex = "kpi"
    };

    [Fact]
    public async Task ReadPassportAsync_HappyPath_OrchestratesSessionInOrderAndReturnsResult()
    {
        MrzScanResult mrz = SampleMrz();
        byte[] dg1 = { 1, 2, 3 };
        byte[] dg2 = { 4, 5, 6, 7 };

        var mrzReader = new Mock<IMrzReader>();
        mrzReader.Setup(m => m.ReadMrzAsync(It.IsAny<CancellationToken>())).ReturnsAsync(mrz);

        var session = new Mock<ISmartCardSession>();
        var sequence = new MockSequence();
        session.InSequence(sequence).Setup(s => s.ConnectAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        session.InSequence(sequence).Setup(s => s.EstablishSecureSessionAsync(mrz.KPiHex, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        session.InSequence(sequence).Setup(s => s.ReadDataGroup1Async(It.IsAny<CancellationToken>())).ReturnsAsync(dg1);
        session.InSequence(sequence).Setup(s => s.ReadDataGroup2Async(It.IsAny<CancellationToken>())).ReturnsAsync(dg2);

        var sessionFactory = new Mock<ISmartCardSessionFactory>();
        sessionFactory.Setup(f => f.CreateSession()).Returns(session.Object);

        var gate = new Mock<IReaderOperationGate>();
        gate.Setup(g => g.TryBeginRead()).Returns(true);

        var lastReadCache = new Mock<ILastPassportReadCache>();

        var service = new PassportReadService(
            mrzReader.Object,
            sessionFactory.Object,
            gate.Object,
            lastReadCache.Object,
            NullLogger<PassportReadService>.Instance);

        PassportReadResult result = await service.ReadPassportAsync(CancellationToken.None);

        Assert.Equal(mrz.Line1, result.MrzLine1);
        Assert.Equal(mrz.Line2, result.MrzLine2);
        Assert.Equal(dg1, result.DataGroup1);
        Assert.Equal(dg2, result.DataGroup2);

        session.Verify(s => s.ConnectAsync(It.IsAny<CancellationToken>()), Times.Once);
        session.Verify(s => s.EstablishSecureSessionAsync(mrz.KPiHex, It.IsAny<CancellationToken>()), Times.Once);
        session.Verify(s => s.ReadDataGroup1Async(It.IsAny<CancellationToken>()), Times.Once);
        session.Verify(s => s.ReadDataGroup2Async(It.IsAny<CancellationToken>()), Times.Once);
        session.Verify(s => s.Dispose(), Times.Once);

        gate.Verify(g => g.TryBeginRead(), Times.Once);
        gate.Verify(g => g.EndRead(), Times.Once);

        lastReadCache.Verify(c => c.Set(It.Is<PassportReadResult>(r => r == result)), Times.Once);
    }

    [Fact]
    public async Task ReadPassportAsync_WhenReaderBusy_ThrowsWithoutTouchingMrzOrSession()
    {
        var mrzReader = new Mock<IMrzReader>();
        var sessionFactory = new Mock<ISmartCardSessionFactory>();
        var gate = new Mock<IReaderOperationGate>();
        gate.Setup(g => g.TryBeginRead()).Returns(false);

        var lastReadCache = new Mock<ILastPassportReadCache>();

        var service = new PassportReadService(
            mrzReader.Object,
            sessionFactory.Object,
            gate.Object,
            lastReadCache.Object,
            NullLogger<PassportReadService>.Instance);

        await Assert.ThrowsAsync<ReaderBusyException>(() => service.ReadPassportAsync(CancellationToken.None));

        mrzReader.Verify(m => m.ReadMrzAsync(It.IsAny<CancellationToken>()), Times.Never);
        sessionFactory.Verify(f => f.CreateSession(), Times.Never);
        gate.Verify(g => g.EndRead(), Times.Never);
    }

    [Fact]
    public async Task ReadPassportAsync_WhenMrzReadFails_StillReleasesGate()
    {
        var mrzReader = new Mock<IMrzReader>();
        mrzReader.Setup(m => m.ReadMrzAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OcrReadException("boom"));

        var sessionFactory = new Mock<ISmartCardSessionFactory>();
        var gate = new Mock<IReaderOperationGate>();
        gate.Setup(g => g.TryBeginRead()).Returns(true);

        var lastReadCache = new Mock<ILastPassportReadCache>();

        var service = new PassportReadService(
            mrzReader.Object,
            sessionFactory.Object,
            gate.Object,
            lastReadCache.Object,
            NullLogger<PassportReadService>.Instance);

        await Assert.ThrowsAsync<OcrReadException>(() => service.ReadPassportAsync(CancellationToken.None));

        gate.Verify(g => g.EndRead(), Times.Once);
        sessionFactory.Verify(f => f.CreateSession(), Times.Never);
    }
}

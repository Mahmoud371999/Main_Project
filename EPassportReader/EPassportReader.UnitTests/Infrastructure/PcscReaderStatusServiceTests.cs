using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.SmartCard;
using EPassportReader.Infrastructure.SmartCard;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace EPassportReader.UnitTests.Infrastructure;

/// <summary>
/// Only the gate short-circuit branch is unit-testable here: the "not busy"
/// path calls the real PC/SC service directly (ContextFactory.Instance),
/// which has no injected seam to fake. That branch was verified manually
/// against this machine's real PC/SC service in an earlier phase, not here.
/// </summary>
public class PcscReaderStatusServiceTests
{
    [Fact]
    public async Task GetStatusAsync_WhenGateBusy_ReturnsReading_WithoutProbingPcsc()
    {
        var gate = new Mock<IReaderOperationGate>();
        gate.Setup(g => g.IsBusy).Returns(true);

        var service = new PcscReaderStatusService(gate.Object, NullLogger<PcscReaderStatusService>.Instance);

        ReaderState state = await service.GetStatusAsync(CancellationToken.None);

        Assert.Equal(ReaderState.Reading, state);
    }
}

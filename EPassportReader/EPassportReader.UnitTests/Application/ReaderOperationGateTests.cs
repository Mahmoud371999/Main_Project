using EPassportReader.Application.Services;
using Xunit;

namespace EPassportReader.UnitTests.Application;

public class ReaderOperationGateTests
{
    [Fact]
    public void TryBeginRead_WhenIdle_SucceedsAndMarksBusy()
    {
        var gate = new ReaderOperationGate();

        bool acquired = gate.TryBeginRead();

        Assert.True(acquired);
        Assert.True(gate.IsBusy);
    }

    [Fact]
    public void TryBeginRead_WhenAlreadyBusy_Fails()
    {
        var gate = new ReaderOperationGate();
        gate.TryBeginRead();

        bool secondAttempt = gate.TryBeginRead();

        Assert.False(secondAttempt);
    }

    [Fact]
    public void EndRead_ReleasesGate_SoASubsequentReadCanStart()
    {
        var gate = new ReaderOperationGate();
        gate.TryBeginRead();

        gate.EndRead();

        Assert.False(gate.IsBusy);
        Assert.True(gate.TryBeginRead());
    }

    [Fact]
    public async Task TryBeginRead_UnderConcurrentAttempts_OnlyOneSucceeds()
    {
        var gate = new ReaderOperationGate();

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(gate.TryBeginRead)));

        Assert.Single(results, r => r);
    }
}

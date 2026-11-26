using EPassportReader.Application.Services;
using EPassportReader.Domain.Passport;
using Xunit;

namespace EPassportReader.UnitTests.Application;

public class LastPassportReadCacheTests
{
    [Fact]
    public void Get_BeforeAnySet_ReturnsNull()
    {
        var cache = new LastPassportReadCache();

        Assert.Null(cache.Get());
    }

    [Fact]
    public void Set_ThenGet_ReturnsTheStoredResult()
    {
        var cache = new LastPassportReadCache();
        var result = new PassportReadResult
        {
            MrzLine1 = "line1",
            MrzLine2 = "line2",
            DataGroup1 = new byte[] { 1 },
            DataGroup2 = new byte[] { 2 }
        };

        cache.Set(result);

        Assert.Same(result, cache.Get());
    }

    [Fact]
    public void Set_Twice_OverwritesThePreviousResult()
    {
        var cache = new LastPassportReadCache();
        var first = new PassportReadResult { MrzLine1 = "a", MrzLine2 = "a", DataGroup1 = [], DataGroup2 = [] };
        var second = new PassportReadResult { MrzLine1 = "b", MrzLine2 = "b", DataGroup1 = [], DataGroup2 = [] };

        cache.Set(first);
        cache.Set(second);

        Assert.Same(second, cache.Get());
    }
}

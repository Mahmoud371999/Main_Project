using EPassportReader.Domain.Ecc;
using Xunit;

namespace EPassportReader.UnitTests.Domain;

public class EccCurveFactoryTests
{
    [Fact]
    public void CreateFromEFCardAccess_DetectsBrainpoolP192r1()
    {
        // Real EF.CardAccess prefix observed for Brainpool P192r1, as used
        // by ECCurveFactory's own detection logic.
        var curve = ECCurveFactory.CreateFromEFCardAccess("0A04007F00070202040202020102010D020112");

        Assert.IsType<BrainpoolP192r1Parameters>(curve);
        Assert.Equal(24, curve.CoordinateSize);
    }

    [Fact]
    public void CreateFromEFCardAccess_DetectsNistP256()
    {
        var curve = ECCurveFactory.CreateFromEFCardAccess("0A04007F00070202020202020102010D020112");

        Assert.IsType<NISTP256Parameters>(curve);
        Assert.Equal(32, curve.CoordinateSize);
    }

    [Fact]
    public void CreateFromEFCardAccess_UnknownPrefix_FallsBackToBrainpool()
    {
        var curve = ECCurveFactory.CreateFromEFCardAccess("FFFFFFFFFFFFFFFFFFFFFF");

        Assert.IsType<BrainpoolP192r1Parameters>(curve);
    }

    [Fact]
    public void CreateFromEFCardAccess_NullOrEmpty_Throws()
    {
        Assert.Throws<ArgumentException>(() => ECCurveFactory.CreateFromEFCardAccess(""));
    }

    [Fact]
    public void GetDefaultDTermHex_ReturnsExpectedLengthForEachCurve()
    {
        string brainpoolDTerm = ECCurveFactory.GetDefaultDTermHex(new BrainpoolP192r1Parameters());
        string nistDTerm = ECCurveFactory.GetDefaultDTermHex(new NISTP256Parameters());

        Assert.Equal(48, brainpoolDTerm.Length); // 24 bytes
        Assert.Equal(64, nistDTerm.Length);      // 32 bytes
    }
}

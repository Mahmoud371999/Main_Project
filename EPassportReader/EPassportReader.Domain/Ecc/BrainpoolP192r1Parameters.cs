using System.Numerics;

namespace EPassportReader.Domain.Ecc;

public class BrainpoolP192r1Parameters : IECCurveParameters
{
    public BigInteger P { get; }
    public BigInteger A { get; }
    public BigInteger B { get; }
    public BigInteger Gx { get; }
    public BigInteger Gy { get; }
    public BigInteger Q { get; }
    public BigInteger H { get; }
    public string CurveName => "BrainpoolP192r1";
    public int CoordinateSize => 24;

    public BrainpoolP192r1Parameters()
    {
        P = ParseHex("C302F41D932A36CDA7A3463093D18DB78FCE476DE1A86297");
        A = ParseHex("6A91174076B1E0E19C39C031FE8685C1CAE040E5C69A28EF");
        B = ParseHex("469A28EF7C28CCA3DC721D044F4496BCCA7EF4146FBF25C9");
        Gx = ParseHex("C0A0647EAAB6A48753B033C56CB0F0900A2F5C4853375FD6");
        Gy = ParseHex("14B690866ABD5BB88B5F4828C1490002E6773FA2FA299B8F");
        Q = ParseHex("C302F41D932A36CDA7A3462F9E9E916B5BE8F1029AC4ACC1");
        H = ParseHex("1");
    }

    private static BigInteger ParseHex(string hex)
    {
        if (hex.Length > 0 && "89ABCDEFabcdef".Contains(hex[0].ToString()))
            hex = "0" + hex;

        return BigInteger.Parse(hex, System.Globalization.NumberStyles.HexNumber);
    }
}

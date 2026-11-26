using System.Numerics;

namespace EPassportReader.Domain.Ecc;

public class NISTP256Parameters : IECCurveParameters
{
    public BigInteger P { get; }
    public BigInteger A { get; }
    public BigInteger B { get; }
    public BigInteger Gx { get; }
    public BigInteger Gy { get; }
    public BigInteger Q { get; }
    public BigInteger H { get; }
    public string CurveName => "NIST P-256 (secp256r1)";
    public int CoordinateSize => 32;

    public NISTP256Parameters()
    {
        P = ParseHex("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF");
        A = ParseHex("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFC");
        B = ParseHex("5AC635D8AA3A93E7B3EBBD55769886BC651D06B0CC53B0F63BCE3C3E27D2604B");
        Gx = ParseHex("6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296");
        Gy = ParseHex("4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5");
        Q = ParseHex("FFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551");
        H = BigInteger.One;
    }


    public NISTP256Parameters(
        BigInteger p, BigInteger a, BigInteger b,
        BigInteger gx, BigInteger gy, BigInteger q)
    {
        P = p;
        A = a;
        B = b;
        Gx = gx;
        Gy = gy;
        Q = q;
        H = BigInteger.One;
    }

    private static BigInteger ParseHex(string hex)
    {
        if (hex.Length > 0 && "89ABCDEFabcdef".Contains(hex[0].ToString()))
            hex = "0" + hex;

        return BigInteger.Parse(hex, System.Globalization.NumberStyles.HexNumber);
    }
}

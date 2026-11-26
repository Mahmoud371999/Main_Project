using System.Numerics;
using System.Security.Cryptography;
using EPassportReader.Domain.Ecc;

public class DH_PCD_PK
{

    private readonly IECCurveParameters _curveParams;

    public BigInteger SK_PICC_DH1 { get; private set; }

    public DH_PCD_PK(IECCurveParameters curveParams)
    {
        _curveParams = curveParams ?? throw new ArgumentNullException(nameof(curveParams));
    }

    private string ToHexStringPadded(BigInteger value, int exactLength)
    {
        string hex = value.ToString("X");
        if (hex.Length < exactLength)
            hex = hex.PadLeft(exactLength, '0');
        else if (hex.Length > exactLength)
            hex = hex.Substring(hex.Length - exactLength);

        return hex;
    }

    private class Point
    {
        public BigInteger? X;
        public BigInteger? Y;
        public bool IsInfinity;

        public Point() { IsInfinity = true; }
        public Point(BigInteger x, BigInteger y)
        {
            X = x; Y = y; IsInfinity = false;
        }
    }

    private BigInteger Mod(BigInteger x)
        => (x % _curveParams.P + _curveParams.P) % _curveParams.P;

    private BigInteger ModInverse(BigInteger a)
    {
        BigInteger t = 0, newT = 1;
        BigInteger r = _curveParams.P, newR = Mod(a);

        while (newR != 0)
        {
            BigInteger q = r / newR;
            (t, newT) = (newT, t - q * newT);
            (r, newR) = (newR, r - q * newR);
        }

        return t < 0 ? t + _curveParams.P : t;
    }

    private Point ECPointAdd(Point P, Point Q)
    {
        if (P.IsInfinity) return Q;
        if (Q.IsInfinity) return P;

        BigInteger s;

        if (P.X == Q.X)
        {
            if (P.Y != Q.Y) return new Point();
            s = Mod((3 * P.X!.Value * P.X!.Value + _curveParams.A) *
                    ModInverse(2 * P.Y!.Value));
        }
        else
        {
            s = Mod((Q.Y!.Value - P.Y!.Value) *
                    ModInverse(Q.X!.Value - P.X!.Value));
        }

        BigInteger x3 = Mod(s * s - P.X!.Value - Q.X!.Value);
        BigInteger y3 = Mod(s * (P.X!.Value - x3) - P.Y!.Value);

        return new Point(x3, y3);
    }

    private Point ECScalarMultiply(BigInteger k, Point P)
    {
        Point R = new Point();
        Point A = new Point(P.X!.Value, P.Y!.Value);

        while (k > 0)
        {
            if ((k & 1) == 1)
                R = ECPointAdd(R, A);

            A = ECPointAdd(A, A);
            k >>= 1;
        }
        return R;
    }

    private BigInteger GenerateRandomPrivateKey()
    {
        byte[] bytes = new byte[_curveParams.CoordinateSize];
        RandomNumberGenerator.Fill(bytes);

        BigInteger k = new BigInteger(bytes, isUnsigned: true);
        k %= _curveParams.Q;
        return k == 0 ? 1 : k;
    }

    public string GenerateUncompressedPublicKey()
    {
        SK_PICC_DH1 = GenerateRandomPrivateKey();

        int hexLength = _curveParams.CoordinateSize * 2;
        Console.WriteLine($"SK_PICC_DH1 = {ToHexStringPadded(SK_PICC_DH1, hexLength)}");

        Point G = new Point(_curveParams.Gx, _curveParams.Gy);
        Point PK = ECScalarMultiply(SK_PICC_DH1, G);

        string x = ToHexStringPadded(PK.X!.Value, hexLength);
        string y = ToHexStringPadded(PK.Y!.Value, hexLength);

        string pub = $"04{x}{y}";
        Console.WriteLine($"PK_PICC_DH1 ({_curveParams.CurveName}) = {pub}");

        return pub;
    }
}

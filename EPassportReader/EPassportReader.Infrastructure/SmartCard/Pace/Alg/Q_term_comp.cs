using System.Numerics;
using EPassportReader.Domain.Ecc;

public class Q_term_comp
{

    private readonly IECCurveParameters _curveParams;


    public string? Full_Q_term { get; private set; }


    public Q_term_comp(IECCurveParameters curveParams)
    {
        _curveParams = curveParams ?? throw new ArgumentNullException(nameof(curveParams));
    }

    private static BigInteger ParseHex(string hex)
    {
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            hex = hex.Substring(2);

        if (hex.Length > 0 && "89ABCDEFabcdef".Contains(hex[0]))
            hex = "0" + hex;

        return BigInteger.Parse(hex, System.Globalization.NumberStyles.HexNumber);
    }

    private class Point
    {
        public BigInteger X;
        public BigInteger Y;
        public bool IsInfinity;

        public Point() { IsInfinity = true; }
        public Point(BigInteger x, BigInteger y)
        {
            X = x; Y = y; IsInfinity = false;
        }
    }

    private BigInteger Mod(BigInteger x)
        => (x % _curveParams.P + _curveParams.P) % _curveParams.P;

    private BigInteger ModInv(BigInteger x)
    {
        x = Mod(x);
        if (x.IsZero)
            throw new Exception("Inverse of zero");
        return BigInteger.ModPow(x, _curveParams.P - 2, _curveParams.P);
    }

    private Point PointAdd(Point P, Point Q)
    {
        if (P.IsInfinity) return Q;
        if (Q.IsInfinity) return P;

        BigInteger dx = Mod(Q.X - P.X);
        BigInteger dy = Mod(Q.Y - P.Y);

        if (dx.IsZero && Mod(P.Y + Q.Y).IsZero)
            return new Point();

        BigInteger λ =
            dx.IsZero
                ? Mod((3 * P.X * P.X + _curveParams.A) * ModInv(2 * P.Y))
                : Mod(dy * ModInv(dx));

        BigInteger x3 = Mod(λ * λ - P.X - Q.X);
        BigInteger y3 = Mod(λ * (P.X - x3) - P.Y);

        return new Point(x3, y3);
    }

    private Point ScalarMul(BigInteger k, Point P)
    {
        Point R = new Point();
        Point A = new Point(P.X, P.Y);

        while (k > 0)
        {
            if ((k & 1) == 1)
                R = PointAdd(R, A);
            A = PointAdd(A, A);
            k >>= 1;
        }
        return R;
    }

    public void Run(string gTildeX, string gTildeY, string dTermHex)
    {
        if (string.IsNullOrEmpty(gTildeX) || string.IsNullOrEmpty(gTildeY))
        {
            Console.WriteLine("❌ Ĝ not set. Q_term aborted.");
            return;
        }

        BigInteger Gtx = ParseHex(gTildeX);
        BigInteger Gty = ParseHex(gTildeY);

        Point G_tilde = new Point(Mod(Gtx), Mod(Gty));

        BigInteger d_term = ParseHex(dTermHex);

        Point Q = ScalarMul(d_term, G_tilde);

        int expectedLength = _curveParams.CoordinateSize * 2;

        string Qx = Mod(Q.X).ToString("X");
        string Qy = Mod(Q.Y).ToString("X");

        if (Qx.Length > expectedLength)
            Qx = Qx.Substring(Qx.Length - expectedLength);
        else if (Qx.Length < expectedLength)
            Qx = Qx.PadLeft(expectedLength, '0');

        if (Qy.Length > expectedLength)
            Qy = Qy.Substring(Qy.Length - expectedLength);
        else if (Qy.Length < expectedLength)
            Qy = Qy.PadLeft(expectedLength, '0');

        Full_Q_term = Qx + Qy;

        Console.WriteLine($"\nTerminal Public Key Q_term ({_curveParams.CurveName}):");
        Console.WriteLine($"Q_term.x = {Qx}");
        Console.WriteLine($"Q_term.y = {Qy}");
        Console.WriteLine($"Full_Q_term = {Full_Q_term}");
        Console.WriteLine($"\n✅ Q_term coordinates are {Qx.Length} hex chars ({Qx.Length / 2} bytes) each");
    }
}

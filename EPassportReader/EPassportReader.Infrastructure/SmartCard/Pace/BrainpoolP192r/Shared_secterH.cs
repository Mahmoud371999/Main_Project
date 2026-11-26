using System.Numerics;
using EPassportReader.Domain.Ecc;

public class Shared_secterH
{

    private readonly IECCurveParameters _curveParams;
    private readonly DH_PCD_PK _dhPcdPk;

    private BigInteger xQ;
    private BigInteger yQ;

    public string? Shared_Secret_H_X { get; private set; }
    public string? Shared_Secret_H_Y { get; private set; }


    public Shared_secterH(IECCurveParameters curveParams, DH_PCD_PK dhPcdPk)
    {
        _curveParams = curveParams ?? throw new ArgumentNullException(nameof(curveParams));
        _dhPcdPk = dhPcdPk ?? throw new ArgumentNullException(nameof(dhPcdPk));
    }

    public void SetPublicKeyFromBytes(byte[] xBytes, byte[] yBytes)
    {
        xQ = FromHex(BytesToHex(xBytes));
        yQ = FromHex(BytesToHex(yBytes));
    }

    public void Run()
    {
        if (xQ == 0 || yQ == 0)
        {
            Console.WriteLine("❌ Q not set. Shared secret aborted.");
            return;
        }

        BigInteger d = _dhPcdPk.SK_PICC_DH1;

        Console.WriteLine($"Private key d ({_curveParams.CurveName}) = " + ToHexNoLeadingZero(d));
        Console.WriteLine();

        var Q = (xQ, yQ);

        BigInteger lhs = Mod(yQ * yQ);
        BigInteger rhs = Mod(BigInteger.Pow(xQ, 3) + _curveParams.A * xQ + _curveParams.B);

        Console.WriteLine($"Is Q on the curve ({_curveParams.CurveName})? -> " + (lhs == rhs));
        Console.WriteLine();

        if (lhs != rhs)
        {
            Console.WriteLine("❌ Invalid Q. Abort.");
            return;
        }

        var H = ScalarMul(d, Q);

        if (H == null)
        {
            Console.WriteLine("❌ Shared secret is infinity.");
            return;
        }

        Shared_Secret_H_X = ToHexNoLeadingZero(H.Value.x);
        Shared_Secret_H_Y = ToHexNoLeadingZero(H.Value.y);

        Console.WriteLine($"Shared secret Hx ({_curveParams.CurveName}) = " + Shared_Secret_H_X);
        Console.WriteLine($"Shared secret Hy ({_curveParams.CurveName}) = " + Shared_Secret_H_Y);
    }


    private BigInteger Mod(BigInteger x)
        => (x % _curveParams.P + _curveParams.P) % _curveParams.P;

    private BigInteger ModInv(BigInteger x)
        => BigInteger.ModPow(Mod(x), _curveParams.P - 2, _curveParams.P);

    private (BigInteger x, BigInteger y)? PointAdd(
        (BigInteger x, BigInteger y)? P,
        (BigInteger x, BigInteger y)? Q)
    {
        if (P == null) return Q;
        if (Q == null) return P;

        BigInteger x1 = P.Value.x, y1 = P.Value.y;
        BigInteger x2 = Q.Value.x, y2 = Q.Value.y;

        if (x1 == x2 && Mod(y1 + y2) == 0)
            return null;

        BigInteger λ =
            (x1 == x2)
            ? Mod((3 * x1 * x1 + _curveParams.A) * ModInv(2 * y1))
            : Mod((y2 - y1) * ModInv(x2 - x1));

        BigInteger x3 = Mod(λ * λ - x1 - x2);
        BigInteger y3 = Mod(λ * (x1 - x3) - y1);

        return (x3, y3);
    }

    private (BigInteger x, BigInteger y)? ScalarMul(
        BigInteger k,
        (BigInteger x, BigInteger y) P)
    {
        (BigInteger x, BigInteger y)? R = null;

        foreach (char bit in ToBinaryString(k))
        {
            R = PointAdd(R, R);
            if (bit == '1')
                R = PointAdd(R, P);
        }
        return R;
    }

    private static string ToBinaryString(BigInteger v)
    {
        if (v == 0) return "0";
        string s = "";
        while (v > 0)
        {
            s = ((v & 1) == 1 ? "1" : "0") + s;
            v >>= 1;
        }
        return s;
    }

    private static BigInteger FromHex(string hex)
    {
        if (hex.Length % 2 != 0) hex = "0" + hex;
        byte[] be = Convert.FromHexString(hex);
        byte[] le = new byte[be.Length + 1];
        for (int i = 0; i < be.Length; i++)
            le[i] = be[be.Length - 1 - i];
        return new BigInteger(le);
    }

    private static string BytesToHex(byte[] data)
        => BitConverter.ToString(data).Replace("-", "");

    private static string ToHexNoLeadingZero(BigInteger v)
        => v.ToString("X").TrimStart('0');
}

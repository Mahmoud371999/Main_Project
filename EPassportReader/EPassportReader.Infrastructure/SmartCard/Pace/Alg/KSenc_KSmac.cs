using System.Numerics;
using System.Security.Cryptography;
using System.Globalization;
using EPassportReader.Domain.Ecc;

public class KSenc_KSmac
{
    private readonly IECCurveParameters _curveParams;

    public byte[]? KSenc_bytes { get; private set; }
    public byte[]? KSmac_bytes { get; private set; }
    public string? KSenc_hex { get; private set; }
    public string? KSmac_hex { get; private set; }

    public KSenc_KSmac(IECCurveParameters curveParams)
    {
        _curveParams = curveParams;
    }


    public void ComputeFromKeys(
        BigInteger d_T,
        BigInteger qx,
        BigInteger qy)
    {
        Console.WriteLine("\n[KSenc_KSmac] Computing shared secret Z = d_T × Q_C");

        var Z = EcMul(d_T, (qx, qy));
        if (Z == null)
            throw new CryptographicException("Shared secret is point at infinity");

        BigInteger Zx = Z.Value.x;
        string zxHex = Zx.ToString("X");

        int expected = _curveParams.CoordinateSize * 2;
        if (zxHex.Length > expected)
            zxHex = zxHex[^expected..];
        else if (zxHex.Length < expected)
            zxHex = zxHex.PadLeft(expected, '0');

        Console.WriteLine($"Z.x = {zxHex}");

        DeriveSessionKeys(zxHex);
    }


    // KDF

    private void DeriveSessionKeys(string zxHex)
    {
        byte[] Z = HexToBytes(zxHex);

        KSenc_bytes = Kdf(Z, 1)[..16];
        KSmac_bytes = Kdf(Z, 2)[..16];

        KSenc_hex = BytesToHex(KSenc_bytes);
        KSmac_hex = BytesToHex(KSmac_bytes);

        Console.WriteLine($"KSenc = {KSenc_hex}");
        Console.WriteLine($"KSmac = {KSmac_hex}");
    }

    private static byte[] Kdf(byte[] Z, int counter)
    {
        byte[] c = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(c);

        byte[] input = new byte[Z.Length + 4];
        Buffer.BlockCopy(Z, 0, input, 0, Z.Length);
        Buffer.BlockCopy(c, 0, input, Z.Length, 4);

        using var sha1 = SHA1.Create();
        return sha1.ComputeHash(input);
    }


    private BigInteger Mod(BigInteger x)
    {
        x %= _curveParams.P;
        if (x < 0) x += _curveParams.P;
        return x;
    }

    private BigInteger ModInv(BigInteger x)
    {
        return BigInteger.ModPow(x, _curveParams.P - 2, _curveParams.P);
    }

    private (BigInteger x, BigInteger y)? EcAdd(
        (BigInteger x, BigInteger y)? P,
        (BigInteger x, BigInteger y)? Q)
    {
        if (P == null) return Q;
        if (Q == null) return P;

        var (x1, y1) = P.Value;
        var (x2, y2) = Q.Value;

        if (x1 == x2 && (y1 + y2) % _curveParams.P == 0)
            return null;

        BigInteger lambda =
            P != Q
            ? ((y2 - y1) * ModInv(x2 - x1)) % _curveParams.P
            : ((3 * x1 * x1 + _curveParams.A) * ModInv(2 * y1)) % _curveParams.P;

        BigInteger x3 = lambda * lambda - x1 - x2;
        BigInteger y3 = lambda * (x1 - x3) - y1;

        return (Mod(x3), Mod(y3));
    }

    private (BigInteger x, BigInteger y)? EcMul(
        BigInteger k,
        (BigInteger x, BigInteger y)? P)
    {
        (BigInteger x, BigInteger y)? R = null;
        var Q = P;

        while (k > 0)
        {
            if (!k.IsEven)
                R = EcAdd(R, Q);

            Q = EcAdd(Q, Q);
            k >>= 1;
        }
        return R;
    }


    private static byte[] HexToBytes(string hex)
    {
        byte[] r = new byte[hex.Length / 2];
        for (int i = 0; i < r.Length; i++)
            r[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber);
        return r;
    }

    private static string BytesToHex(byte[] b)
        => BitConverter.ToString(b).Replace("-", "");
}

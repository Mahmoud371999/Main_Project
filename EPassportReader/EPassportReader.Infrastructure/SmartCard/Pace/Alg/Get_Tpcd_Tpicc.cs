using System.Numerics;
using System.Globalization;
using System.Security.Cryptography;
using EPassportReader.Domain.Ecc;

public class Get_Tpcd_Tpicc
{
    private readonly IECCurveParameters _curveParams;
    private KSenc_KSmac? _ks;

    public string? TIFD_hex { get; private set; }
    public string? Token_APDU { get; private set; }

    public byte[]? KSenc_bytes => _ks?.KSenc_bytes;
    public byte[]? KSmac_bytes => _ks?.KSmac_bytes;
    public string? KSenc_hex => _ks?.KSenc_hex;
    public string? KSmac_hex => _ks?.KSmac_hex;

    private string? efCardAccessData;
    private string? qChipX;
    private string? qChipY;
    private string? qTermFull;

    public Get_Tpcd_Tpicc(IECCurveParameters curveParams)
    {
        _curveParams = curveParams;
    }


    public void SetEFCardAccessData(string hex)
    {
        efCardAccessData = hex[..22];
    }

    public void SetChipPublicKey(byte[] response)
    {
        byte[] data = response[..^2];
        int c = _curveParams.CoordinateSize;

        byte[] q = data.Skip(5).Take(c * 2).ToArray();
        qChipX = BytesToHex(q.Take(c).ToArray());
        qChipY = BytesToHex(q.Skip(c).Take(c).ToArray());

        qTermFull = qChipX + qChipY;
    }

    public void SetTerminalQTerm(string terminalQTerm)
    {
        Console.WriteLine($"[Get_Tpcd_Tpicc] Terminal Q_term = {terminalQTerm}");
    }


    public void Run(string dTermHex)
    {
        if (efCardAccessData == null || qChipX == null || qChipY == null)
            throw new InvalidOperationException("Input data not set");

        BigInteger d_T = FromHex(dTermHex);
        BigInteger qx = FromHex(qChipX);
        BigInteger qy = FromHex(qChipY);

        _ks = new KSenc_KSmac(_curveParams);
        _ks.ComputeFromKeys(d_T, qx, qy);

        string input =
            $"7F493F06{efCardAccessData}863104{qTermFull}";

        byte[] mac = AesCmac(KSmac_bytes!, HexToBytes(input));
        TIFD_hex = BytesToHex(mac[..8]);

        Token_APDU = $"008600000C7C0A8508{TIFD_hex}00";
    }


    private static BigInteger FromHex(string hex)
        => BigInteger.Parse("00" + hex, NumberStyles.HexNumber);

    private static byte[] HexToBytes(string hex)
    {
        byte[] r = new byte[hex.Length / 2];
        for (int i = 0; i < r.Length; i++)
            r[i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber);
        return r;
    }

    private static string BytesToHex(byte[] b)
        => BitConverter.ToString(b).Replace("-", "");


    private static byte[] AesCmac(byte[] key, byte[] msg)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;

        byte[] zero = new byte[16];
        byte[] L;

        using (var e = aes.CreateEncryptor())
            L = e.TransformFinalBlock(zero, 0, 16);

        byte[] K1 = Subkey(L);
        byte[] K2 = Subkey(K1);

        int n = (msg.Length + 15) / 16;
        bool complete = msg.Length % 16 == 0 && msg.Length != 0;

        byte[] Mlast = new byte[16];
        if (complete)
            Xor(Block(msg, (n - 1) * 16), K1, Mlast);
        else
            Xor(Pad(Block(msg, (n - 1) * 16)), K2, Mlast);

        byte[] X = new byte[16];
        byte[] Y = new byte[16];

        using var enc = aes.CreateEncryptor();
        for (int i = 0; i < n - 1; i++)
        {
            Xor(X, Block(msg, i * 16), Y);
            X = enc.TransformFinalBlock(Y, 0, 16);
        }

        Xor(X, Mlast, Y);
        return enc.TransformFinalBlock(Y, 0, 16);
    }

    private static byte[] Subkey(byte[] L)
    {
        byte[] K = Shift(L);
        if ((L[0] & 0x80) != 0) K[15] ^= 0x87;
        return K;
    }

    private static byte[] Shift(byte[] b)
    {
        byte[] r = new byte[16];
        byte c = 0;
        for (int i = 15; i >= 0; i--)
        {
            r[i] = (byte)((b[i] << 1) | c);
            c = (byte)((b[i] & 0x80) != 0 ? 1 : 0);
        }
        return r;
    }

    private static byte[] Pad(byte[] b)
    {
        byte[] r = new byte[16];
        Array.Copy(b, r, b.Length);
        r[b.Length] = 0x80;
        return r;
    }

    private static void Xor(byte[] a, byte[] b, byte[] r)
    {
        for (int i = 0; i < 16; i++)
            r[i] = (byte)(a[i] ^ b[i]);
    }

    private static byte[] Block(byte[] src, int off)
    {
        byte[] r = new byte[Math.Min(16, src.Length - off)];
        Array.Copy(src, off, r, 0, r.Length);
        return r;
    }
}

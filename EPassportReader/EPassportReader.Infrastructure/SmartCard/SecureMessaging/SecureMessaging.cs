using System.Security.Cryptography;

public class SecureMessaging
{

    private readonly byte[] _ksenc;
    private readonly byte[] _ksmac;


    private readonly byte[] SSC = new byte[16];


    public SecureMessaging(byte[] ksenc, byte[] ksmac)
    {
        _ksenc = ksenc ?? throw new ArgumentNullException(nameof(ksenc));
        _ksmac = ksmac ?? throw new ArgumentNullException(nameof(ksmac));

        if (_ksenc.Length != 16)
            throw new ArgumentException("KSenc must be 16 bytes", nameof(ksenc));
        if (_ksmac.Length != 16)
            throw new ArgumentException("KSmac must be 16 bytes", nameof(ksmac));
    }

    public void InitializeSSC(ulong startValue)
    {
        byte[] sscBytes = BitConverter.GetBytes(startValue);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(sscBytes);

        Array.Clear(SSC, 0, SSC.Length);
        Array.Copy(sscBytes, 0, SSC, 16 - sscBytes.Length, sscBytes.Length);

        Console.WriteLine($"[SecureMessaging] SSC initialized to {GetSSC()}");
    }


    private void IncSSC()
    {
        for (int i = 15; i >= 0; i--)
        {
            SSC[i]++;
            if (SSC[i] != 0)
                break;
        }
    }


    public void AdvanceSSCForResponse()
    {
        IncSSC();
    }


    private static byte[] Pad7816(byte[] data)
    {
        int padLen = 16 - ((data.Length + 1) % 16);
        if (padLen == 16) padLen = 0;

        byte[] r = new byte[data.Length + 1 + padLen];
        Buffer.BlockCopy(data, 0, r, 0, data.Length);
        r[data.Length] = 0x80;
        return r;
    }


    private byte[] AesEcbEncrypt(byte[] data)
    {
        using var aes = Aes.Create();
        aes.Key = _ksenc;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        return aes.CreateEncryptor().TransformFinalBlock(data, 0, data.Length);
    }

    private byte[] AesCbcEncrypt(byte[] iv, byte[] data)
    {
        using var aes = Aes.Create();
        aes.Key = _ksenc;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.None;
        return aes.CreateEncryptor().TransformFinalBlock(data, 0, data.Length);
    }


    private byte[] Cmac8(byte[] data)
    {
        using var cmac = new AesCmac(_ksmac);
        byte[] full = cmac.ComputeHash(data);
        byte[] mac8 = new byte[8];
        Buffer.BlockCopy(full, 0, mac8, 0, 8);
        return mac8;
    }

    private static byte[] Concat(byte[] a, byte[] b)
    {
        byte[] r = new byte[a.Length + b.Length];
        Buffer.BlockCopy(a, 0, r, 0, a.Length);
        Buffer.BlockCopy(b, 0, r, a.Length, b.Length);
        return r;
    }


    public byte[] BuildSmCommand(
        byte cla,
        byte ins,
        byte p1,
        byte p2,
        byte[]? data,
        int? le)
    {
        IncSSC();

        byte claSm = (byte)(cla | 0x0C);
        byte[] header = { claSm, ins, p1, p2 };

        byte[] do87 = Array.Empty<byte>();
        byte[] do97 = Array.Empty<byte>();

        if (data != null && data.Length > 0)
        {
            byte[] padded = Pad7816(data);
            byte[] iv = AesEcbEncrypt(SSC);
            byte[] enc = AesCbcEncrypt(iv, padded);

            do87 = new byte[3 + enc.Length];
            do87[0] = 0x87;
            do87[1] = (byte)(enc.Length + 1);
            do87[2] = 0x01;
            Buffer.BlockCopy(enc, 0, do87, 3, enc.Length);
        }

        if (le.HasValue)
        {
            byte leByte = (le.Value == 256) ? (byte)0x00 : (byte)le.Value;
            do97 = new byte[] { 0x97, 0x01, leByte };
        }

        byte[] m = Pad7816(header);
        m = Pad7816(Concat(Concat(m, do87), do97));

        byte[] mac = Cmac8(Concat(SSC, m));

        byte[] do8e = new byte[10];
        do8e[0] = 0x8E;
        do8e[1] = 0x08;
        Buffer.BlockCopy(mac, 0, do8e, 2, 8);

        byte[] body = Concat(Concat(do87, do97), do8e);

        return Concat(
            Concat(header, new byte[] { (byte)body.Length }),
            Concat(body, new byte[] { 0x00 })
        );
    }

    public string GetSSC()
        => BitConverter.ToString(SSC).Replace("-", "");
}

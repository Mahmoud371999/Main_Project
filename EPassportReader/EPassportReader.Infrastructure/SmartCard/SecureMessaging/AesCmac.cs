using System.Security.Cryptography;

public class AesCmac : KeyedHashAlgorithm
{
    private byte[] buffer = Array.Empty<byte>();

    public AesCmac(byte[] key)
    {
        Key = key;
        HashSizeValue = 128;
    }

    public override void Initialize()
    {
        buffer = Array.Empty<byte>();
    }

    protected override void HashCore(byte[] array, int ibStart, int cbSize)
    {
        byte[] tmp = new byte[buffer.Length + cbSize];
        Buffer.BlockCopy(buffer, 0, tmp, 0, buffer.Length);
        Buffer.BlockCopy(array, ibStart, tmp, buffer.Length, cbSize);
        buffer = tmp;
    }

    protected override byte[] HashFinal()
    {
        byte[] L = Encrypt(new byte[16]);
        byte[] K1 = SubKey(L);
        byte[] K2 = SubKey(K1);

        int n = (buffer.Length + 15) / 16;
        if (n == 0) n = 1;

        bool complete = buffer.Length % 16 == 0 && buffer.Length != 0;
        byte[] last = new byte[16];

        if (complete)
        {
            Buffer.BlockCopy(buffer, (n - 1) * 16, last, 0, 16);
            Xor(last, last, K1);
        }
        else
        {
            int r = buffer.Length % 16;
            if (r > 0)
                Buffer.BlockCopy(buffer, (n - 1) * 16, last, 0, r);
            last[r] = 0x80;
            Xor(last, last, K2);
        }

        byte[] x = new byte[16];
        for (int i = 0; i < (n - 1) * 16; i += 16)
        {
            byte[] block = new byte[16];
            Buffer.BlockCopy(buffer, i, block, 0, 16);
            Xor(x, x, block);
            x = Encrypt(x);
        }

        Xor(x, x, last);
        return Encrypt(x);
    }

    private byte[] Encrypt(byte[] block)
    {
        using var aes = Aes.Create();
        aes.Key = Key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        return aes.CreateEncryptor().TransformFinalBlock(block, 0, 16);
    }

    private static byte[] SubKey(byte[] input)
    {
        byte[] r = new byte[16];
        bool carry = (input[0] & 0x80) != 0;

        for (int i = 0; i < 15; i++)
            r[i] = (byte)((input[i] << 1) | (input[i + 1] >> 7));

        r[15] = (byte)(input[15] << 1);
        if (carry) r[15] ^= 0x87;
        return r;
    }

    private static void Xor(byte[] dst, byte[] a, byte[] b)
    {
        for (int i = 0; i < 16; i++)
            dst[i] = (byte)(a[i] ^ b[i]);
    }
}

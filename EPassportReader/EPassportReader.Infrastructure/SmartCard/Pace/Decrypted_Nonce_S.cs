using System.Security.Cryptography;

public class Decrypted_Nonce_S
{
    public string? DecryptedS { get; private set; }

    public void Execute(string Kπ_value, string zHex)
    {
        Console.WriteLine("\n=================================");
        Console.WriteLine("  Decrypting Nonce S");
        Console.WriteLine("=================================\n");

        byte[] Kpi = HexToBytes(Kπ_value);
        byte[] z = HexToBytes(zHex);

        byte[] iv = new byte[16];
        byte[] s;

        using (Aes aes = Aes.Create())
        {
            aes.KeySize = 128;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.None;
            aes.Key = Kpi;
            aes.IV = iv;

            using (ICryptoTransform decryptor = aes.CreateDecryptor())
            {
                s = decryptor.TransformFinalBlock(z, 0, z.Length);
            }
        }

        DecryptedS = BytesToHex(s);

        Console.WriteLine($"z (hex)           = {zHex}");
        Console.WriteLine($"Kπ_value (hex)    = {Kπ_value}");
        Console.WriteLine($"Decrypted s (hex) = {DecryptedS}");
        Console.WriteLine();
    }

    private byte[] HexToBytes(string hex)
    {
        byte[] bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return bytes;
    }

    private string BytesToHex(byte[] data)
    {
        return BitConverter.ToString(data).Replace("-", "");
    }
}

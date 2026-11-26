using PCSC;
using System.Security.Cryptography;

public class SM_APDU
{
    private readonly SCardReader _reader;
    private readonly SecureMessaging _secureMessaging;
    private readonly byte[] _ksenc;
    private readonly byte[] _ksmac;

    private readonly List<(string label, string decryptedHex)> allDecrypted = new();

    public SM_APDU(SCardReader reader, byte[] ksenc, byte[] ksmac)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _ksenc = ksenc ?? throw new ArgumentNullException(nameof(ksenc));
        _ksmac = ksmac ?? throw new ArgumentNullException(nameof(ksmac));

        _secureMessaging = new SecureMessaging(_ksenc, _ksmac);
    }


    public void RunDefaultSequence()
    {
        SelectEmrtd();
        ReadBinarySequence();
        SetMseAT();
        PrintFinalSummary();
    }

    public void SendChipAuthentication(string chipAuthPublicKey)
    {
        byte[] caData = HexToBytes(
            $"7C{(chipAuthPublicKey.Length / 2 + 2):X2}80{chipAuthPublicKey.Length / 2:X2}{chipAuthPublicKey}"
        );

        byte[] smApdu = _secureMessaging.BuildSmCommand(
            0x00, 0x86, 0x00, 0x00,
            caData,
            null
        );

        SendSm(smApdu, "SM GENERAL AUTHENTICATE (Chip Authentication)");
    }

    public List<(string label, string decryptedHex)> GetAllDecrypted()
        => allDecrypted;


    private void SelectEmrtd()
    {
        SendSm(
            _secureMessaging.BuildSmCommand(
                0x00, 0xA4, 0x04, 0x0C,
                HexToBytes("A0000002471001"),
                null
            ),
            "SM SELECT eMRTD"
        );
    }

    private void ReadBinarySequence()
    {
        ReadBinary(0x9E, 0x00, 0x05, "DG1 COM");
        ReadBinary(0x00, 0x05, 0x17, "SOD");
        ReadBinary(0x8E, 0x00, 0x05, "DG14 Header");
        ReadBinary(0x00, 0x05, 0xDF, "DG14 Data Part 1");
        ReadBinary(0x00, 0xE4, 0xA2, "DG14 Data Part 2");
    }

    private void ReadBinary(byte p1, byte p2, int le, string label)
    {
        SendSm(
            _secureMessaging.BuildSmCommand(
                0x00, 0xB0, p1, p2, null, le
            ),
            label
        );
    }

    private void SetMseAT()
    {
        SendSm(
            _secureMessaging.BuildSmCommand(
                0x00, 0x22, 0x41, 0xA4,
                HexToBytes("800A04007F00070202030202"),
                null
            ),
            "SM MSE:Set AT"
        );
    }


    private void SendSm(byte[] apdu, string title)
    {
        Console.WriteLine($"\n[{title}]");
        Console.WriteLine($"SSC = {_secureMessaging.GetSSC()}");
        Console.WriteLine($">> {BytesToHex(apdu)}");

        byte[] recv = new byte[258];
        int len = recv.Length;

        _reader.Transmit(
            SCardPCI.GetPci(_reader.ActiveProtocol),
            apdu, apdu.Length,
            new SCardPCI(),
            recv, ref len
        );

        byte[] response = recv.Take(len).ToArray();
        Console.WriteLine($"<< {BytesToHex(response)}");

        DecryptAndStore(response, title);

        _secureMessaging.AdvanceSSCForResponse();
    }


    private void DecryptAndStore(byte[] response, string title)
    {
        int offset = 0;
        byte[]? encrypted = null;

        while (offset < response.Length - 2)
        {
            if (response[offset] == 0x87)
            {
                int len = response[offset + 1];
                int headerSize = 2;

                if (len == 0x81)
                {
                    len = response[offset + 2];
                    headerSize = 3;
                }

                int cipherStart = offset + headerSize + 1;
                int cipherLen = len - 1;

                encrypted = response
                    .Skip(cipherStart)
                    .Take(cipherLen)
                    .ToArray();
                break;
            }
            offset++;
        }

        if (encrypted == null)
        {
            Console.WriteLine("   (No encrypted data)");
            return;
        }

        if (encrypted.Length % 16 != 0)
        {
            Console.WriteLine($"   ❌ Invalid ciphertext length: {encrypted.Length}");
            return;
        }

        byte[] plaintext = DecryptSMData(encrypted);
        string hex = BytesToHex(plaintext);

        Console.WriteLine($"   ✅ Decrypted: {hex}");
        allDecrypted.Add((title, hex));
    }


    private byte[] DecryptSMData(byte[] encrypted)
    {
        ulong ssc = Convert.ToUInt64(_secureMessaging.GetSSC(), 16) + 1;

        byte[] sscBytes = new byte[16];
        byte[] tmp = BitConverter.GetBytes(ssc);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(tmp);
        Array.Copy(tmp, 0, sscBytes, 16 - tmp.Length, tmp.Length);

        byte[] iv;
        using (var aes = Aes.Create())
        {
            aes.Key = _ksenc;
            aes.Mode = CipherMode.ECB;
            aes.Padding = PaddingMode.None;
            iv = aes.CreateEncryptor().TransformFinalBlock(sscBytes, 0, 16);
        }

        byte[] padded;
        using (var aes = Aes.Create())
        {
            aes.Key = _ksenc;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.None;
            padded = aes.CreateDecryptor()
                .TransformFinalBlock(encrypted, 0, encrypted.Length);
        }

        int i = padded.Length - 1;
        while (i >= 0 && padded[i] == 0x00) i--;
        if (i >= 0 && padded[i] == 0x80)
            return padded[..i];

        return padded;
    }


    private void PrintFinalSummary()
    {
        Console.WriteLine("\n=== DECRYPTED SUMMARY ===");
        foreach (var (label, data) in allDecrypted)
            Console.WriteLine($"[{label}] {data}");
    }


    private static byte[] HexToBytes(string hex)
    {
        byte[] r = new byte[hex.Length / 2];
        for (int i = 0; i < r.Length; i++)
            r[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return r;
    }

    private static string BytesToHex(byte[] d)
        => BitConverter.ToString(d).Replace("-", "");
}

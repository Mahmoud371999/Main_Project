using PCSC;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// CA_SecureMessaging: Secure Messaging for Chip Authentication
/// Uses KSenc_CA and KSmac_CA with SSC starting at 1
/// Enhanced version with complete READ BINARY sequence
/// </summary>
public class Read_DG
{
    private readonly SCardReader _reader;
    private readonly SecureMessaging _secureMessaging;
    private readonly byte[] _ksenc_ca;
    private readonly byte[] _ksmac_ca;

    // Storage for photo data
    private StringBuilder _photoHexBuilder = new StringBuilder();
    public string? Photo_hex { get; private set; }

    // Storage for DG1 (MRZ) data. The original implementation decrypted this
    // data (see ParseResponseWithDecryption) but only printed it to the
    // console instead of capturing it, unlike DG2's Photo_hex. Added here,
    // mirroring the existing DG2 capture pattern, so DG1 can be returned in
    // the structured API result. The APDU sequence and SSC handling below
    // are unchanged.
    private StringBuilder _dg1HexBuilder = new StringBuilder();
    public string? Dg1_hex { get; private set; }

    // ==================================================
    // CONSTRUCTOR
    // ==================================================
    public Read_DG(SCardReader reader, byte[] ksenc_ca, byte[] ksmac_ca)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _ksenc_ca = ksenc_ca ?? throw new ArgumentNullException(nameof(ksenc_ca));
        _ksmac_ca = ksmac_ca ?? throw new ArgumentNullException(nameof(ksmac_ca));

        if (_ksenc_ca.Length != 16)
            throw new ArgumentException("KSenc_CA must be 16 bytes", nameof(ksenc_ca));
        if (_ksmac_ca.Length != 16)
            throw new ArgumentException("KSmac_CA must be 16 bytes", nameof(ksmac_ca));

        _secureMessaging = new SecureMessaging(_ksenc_ca, _ksmac_ca);

        // Initialize SSC to 0x1E (30 decimal) so first command uses 0x1F.
        // This matches the exact number of Secure Messaging round-trips
        // performed by CA_SecureMessaging (SendSelectFile010E +
        // ReadFileDataSequence + ReadEFSOD = 15 round-trips = SSC 30) which
        // must run immediately before this class is constructed.
        _secureMessaging.InitializeSSC(0x1E);
    }

    public void Read_DG1()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ Read DATA GROUP_1                                               ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        _dg1HexBuilder.Clear();

        SendCustomApdu(0x00, 0xB0, 0x81, 0x00, null, 0x05, "Read DG1", _dg1HexBuilder);  // SSC 1F
        SendCustomApdu(0x00, 0xB0, 0x00, 0x05, null, 0x58, "MRZ", _dg1HexBuilder);  // SSC 21

        Dg1_hex = _dg1HexBuilder.ToString();

        Console.WriteLine("\n✅ DG01 reading completed");
    }

    public void Read_DG2()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ Read DATA GROUP_2                                              ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        _photoHexBuilder.Clear();

        SendCustomApdu(0x00, 0xB0, 0x82, 0x00, null, 0x05, "Read DG2", null);

        SendCustomApdu(0x00, 0xB0, 0x00, 0x05, null, 0xdf, "01", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x00, 0xE4, null, 0xDF, "02", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x01, 0xC3, null, 0xDF, "03", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x02, 0xA2, null, 0xDF, "04", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x03, 0x81, null, 0xDF, "05", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x04, 0x60, null, 0xDF, "06", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x05, 0x3F, null, 0xDF, "07", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x06, 0x1E, null, 0xDF, "08", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x06, 0xFD, null, 0xDF, "09", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x07, 0xDC, null, 0xDF, "10", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x08, 0xBB, null, 0xDF, "11", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x09, 0x9A, null, 0xDF, "12", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x0A, 0x79, null, 0xDF, "13", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x0B, 0x58, null, 0xDF, "14", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x0C, 0x37, null, 0xDF, "15", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x0D, 0x16, null, 0xDF, "16", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x0D, 0xF5, null, 0xDF, "17", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x0E, 0xD4, null, 0xDF, "18", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x0F, 0xB3, null, 0xDF, "19", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x10, 0x92, null, 0xDF, "20", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x11, 0x71, null, 0xDF, "21", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x12, 0x50, null, 0xDF, "22", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x13, 0x2F, null, 0xDF, "23", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x14, 0x0E, null, 0xDF, "24", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x14, 0xED, null, 0xDF, "25", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x15, 0xCC, null, 0xDF, "26", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x16, 0xAB, null, 0xDF, "27", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x17, 0x8A, null, 0xDF, "28", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x18, 0x69, null, 0xDF, "29", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x19, 0x48, null, 0xDF, "30", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x1A, 0x27, null, 0xDF, "31", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x1B, 0x06, null, 0xDF, "32", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x1B, 0xE5, null, 0xDF, "33", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x1C, 0xC4, null, 0xDF, "34", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x1D, 0xA3, null, 0xDF, "35", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x1E, 0x82, null, 0xDF, "36", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x1F, 0x61, null, 0xDF, "37", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x20, 0x40, null, 0xDF, "38", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x21, 0x1F, null, 0xDF, "39", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x21, 0xFE, null, 0xDF, "40", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x22, 0xDD, null, 0xDF, "41", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x23, 0xBC, null, 0xDF, "42", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x24, 0x9B, null, 0xDF, "43", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x25, 0x7A, null, 0xDF, "44", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x26, 0x59, null, 0xDF, "45", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x27, 0x38, null, 0xDF, "46", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x28, 0x17, null, 0xDF, "47", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x28, 0xF6, null, 0xDF, "48", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x29, 0xD5, null, 0xDF, "49", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x2A, 0xB4, null, 0xDF, "50", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x2B, 0x93, null, 0xDF, "51", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x2C, 0x72, null, 0xDF, "52", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x2D, 0x51, null, 0xDF, "53", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x2E, 0x30, null, 0xDF, "54", _photoHexBuilder);
        SendCustomApdu(0x00, 0xB0, 0x2F, 0x0F, null, 0xD8, "55", _photoHexBuilder);

        Photo_hex = _photoHexBuilder.ToString();

        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║                    COMPLETE PHOTO DATA (DG2)                  ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine($"Total Length: {Photo_hex.Length} hex chars ({Photo_hex.Length / 2} bytes)");
        Console.WriteLine();
        Console.WriteLine("Complete Photo Hex:");
        Console.WriteLine(Photo_hex);
        Console.WriteLine();
        Console.WriteLine("════════════════════════════════════════════════════════════════");

        Console.WriteLine("\n✅ DG02 reading completed");
    }


    public void SendCustomApdu(byte cla, byte ins, byte p1, byte p2, byte[]? data, int? le, string label, StringBuilder? collector = null)
    {
        byte[] smApdu = _secureMessaging.BuildSmCommand(cla, ins, p1, p2, data, le);
        SendSm(smApdu, label, collector);
    }


    private void SendSm(byte[] apdu, string title, StringBuilder? collector)
    {
        Console.WriteLine($"[{title}]");
        Console.WriteLine($"SSC = {_secureMessaging.GetSSC()}");
        Console.WriteLine($">> {BytesToHex(apdu)}");

        byte[] recv = new byte[258];
        int len = recv.Length;

        var rc = _reader.Transmit(
            SCardPCI.GetPci(_reader.ActiveProtocol),
            apdu, apdu.Length,
            new SCardPCI(),
            recv, ref len
        );

        if (rc != SCardError.Success)
        {
            Console.WriteLine($"❌ Transmit failed: {rc}");
            return;
        }

        byte[] response = recv.Take(len).ToArray();

        Console.WriteLine($"<< {BytesToHex(response)}");

        ParseResponseWithDecryption(response, collector);

        _secureMessaging.AdvanceSSCForResponse();
    }


    private void ParseResponseWithDecryption(byte[] response, StringBuilder? collector)
    {
        if (response.Length < 2)
        {
            Console.WriteLine("❌ Response too short");
            return;
        }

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

                if (cipherStart + cipherLen <= response.Length - 2)
                {
                    encrypted = response
                        .Skip(cipherStart)
                        .Take(cipherLen)
                        .ToArray();
                    break;
                }
            }
            offset++;
        }

        if (encrypted != null && encrypted.Length % 16 == 0)
        {
            byte[] plaintext = DecryptSMData(encrypted);
            string decryptedHex = BytesToHex(plaintext);

            Console.WriteLine($"   ✅ Decrypted: {decryptedHex}");

            if (collector != null)
            {
                collector.Append(decryptedHex);
                Console.WriteLine($"   📸 Added to captured data (Total: {collector.Length} hex chars)");
            }
        }
        else
        {
            Console.WriteLine("   (No encrypted data)");
        }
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
            aes.Key = _ksenc_ca;
            aes.Mode = CipherMode.ECB;
            aes.Padding = PaddingMode.None;
            iv = aes.CreateEncryptor().TransformFinalBlock(sscBytes, 0, 16);
        }

        byte[] padded;
        using (var aes = Aes.Create())
        {
            aes.Key = _ksenc_ca;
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

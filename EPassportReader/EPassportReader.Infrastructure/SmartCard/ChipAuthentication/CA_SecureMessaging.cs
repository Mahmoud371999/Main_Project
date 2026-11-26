using PCSC;
using System.Security.Cryptography;


public class CA_SecureMessaging
{
    private readonly SCardReader _reader;
    private readonly SecureMessaging _secureMessaging;
    private readonly byte[] _ksenc_ca;
    private readonly byte[] _ksmac_ca;


    public CA_SecureMessaging(SCardReader reader, byte[] ksenc_ca, byte[] ksmac_ca)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _ksenc_ca = ksenc_ca ?? throw new ArgumentNullException(nameof(ksenc_ca));
        _ksmac_ca = ksmac_ca ?? throw new ArgumentNullException(nameof(ksmac_ca));

        if (_ksenc_ca.Length != 16)
            throw new ArgumentException("KSenc_CA must be 16 bytes", nameof(ksenc_ca));
        if (_ksmac_ca.Length != 16)
            throw new ArgumentException("KSmac_CA must be 16 bytes", nameof(ksmac_ca));

        _secureMessaging = new SecureMessaging(_ksenc_ca, _ksmac_ca);
    }


    public void SendSelectFile010E()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║     CHIP AUTHENTICATION SECURE MESSAGING - SELECT FILE       ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        Console.WriteLine("Original APDU: 00 A4 02 0C 02 01 0E");
        Console.WriteLine("Command: SELECT FILE");
        Console.WriteLine("File ID: 010E");
        Console.WriteLine();


        byte[] fileId = new byte[] { 0x01, 0x0E };

        byte[] smApdu = _secureMessaging.BuildSmCommand(
            0x00,
            0xA4,
            0x02,
            0x0C,
            fileId,
            null
        );

        SendSm(smApdu, "CA SM SELECT FILE 010E");
    }


    public void ReadFileDataSequence()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║     CHIP AUTHENTICATION - READ FILE DATA SEQUENCE            ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();


        SendCustomApdu(0x00, 0xB0, 0x8F, 0x00, null, 0x05, "CA READ BINARY [8F 00] Le=05");

        SendCustomApdu(0x00, 0xB0, 0x00, 0x05, null, 0xDF, "CA READ BINARY [00 05] Le=DF");

        SendCustomApdu(0x00, 0xB0, 0x00, 0xE4, null, 0x57, "CA READ BINARY [00 E4] Le=57");

        byte[] authData = new byte[] { 0xE6, 0x37, 0x86, 0x86, 0xAE, 0xEE, 0x78, 0xA9 };
        SendCustomApdu(0x00, 0x88, 0x00, 0x00, authData, null, "CA MUTUAL AUTHENTICATE (PlainSignature Value ) ");

        Console.WriteLine("\n✅ File data sequence completed");
        Console.WriteLine("════════════════════════════════════════════════════════════════\n");
    }

    public void ReadEFSOD()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║ Read EF.SOD                                                   ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();


        SendCustomApdu(0x00, 0xB0, 0x9D, 0x00, null, 0x05, "EF.SOD Chunk 1");
        SendCustomApdu(0x00, 0xB0, 0x00, 0x05, null, 0xDF, "EF.SOD Chunk 2");
        SendCustomApdu(0x00, 0xB0, 0x00, 0xE4, null, 0xDF, "EF.SOD Chunk 3");
        SendCustomApdu(0x00, 0xB0, 0x01, 0xC3, null, 0xDF, "EF.SOD Chunk 4");
        SendCustomApdu(0x00, 0xB0, 0x02, 0xA2, null, 0xDF, "EF.SOD Chunk 5");
        SendCustomApdu(0x00, 0xB0, 0x03, 0x81, null, 0xDF, "EF.SOD Chunk 6");
        SendCustomApdu(0x00, 0xB0, 0x04, 0x60, null, 0xDF, "EF.SOD Chunk 7");
        SendCustomApdu(0x00, 0xB0, 0x05, 0x3F, null, 0xDF, "EF.SOD Chunk 8");
        SendCustomApdu(0x00, 0xB0, 0x06, 0x1E, null, 0xDF, "EF.SOD Chunk 9");
        SendCustomApdu(0x00, 0xB0, 0x06, 0xFD, null, 0x79, "EF.SOD Chunk 10 (Final)");

        Console.WriteLine("\n✅ EF.SOD reading completed");
    }


    public void SendCustomApdu(byte cla, byte ins, byte p1, byte p2, byte[]? data, int? le, string label)
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine($"║     {label.PadRight(59)}║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        byte[] smApdu = _secureMessaging.BuildSmCommand(cla, ins, p1, p2, data, le);
        SendSm(smApdu, label);
    }


    private void SendSm(byte[] apdu, string title)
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

        ParseResponseWithDecryption(response);

        _secureMessaging.AdvanceSSCForResponse();
    }


    private void ParseResponseWithDecryption(byte[] response)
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
            Console.WriteLine($"   ✅ Decrypted: {BytesToHex(plaintext)}");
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

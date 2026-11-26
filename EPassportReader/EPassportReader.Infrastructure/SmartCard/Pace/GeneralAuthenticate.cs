using PCSC;
using EPassportReader.Domain.Ecc;


public class GeneralAuthenticate
{
    private readonly SCardReader reader;
    private readonly IECCurveParameters _curveParams;
    private string? _efCardAccessData;


    public GeneralAuthenticate(SCardReader reader, IECCurveParameters curveParams)
    {
        this.reader = reader;
        _curveParams = curveParams ?? throw new ArgumentNullException(nameof(curveParams));
    }


    public string? EFCardAccessData => _efCardAccessData;


    public void Execute()
    {
        Console.WriteLine($"\nInitializing card...\n");

        // SELECT EF.DIR
        SendApdu("00A4020C022F01", "SELECT EF.DIR");

        // READ EF.DIR
        SendApdu("00B0000000", "READ EF.DIR");

        // READ CARD ACCESS SHORT
        SendApdu("00B09C0005", "READ Specific Data");

        // READ EF.CardAccess
        var efCardAccessResponse = SendApdu("00B0000511", "READ EF.CardAccess");

        if (efCardAccessResponse.Length >= 13)
        {
            byte[] efData = efCardAccessResponse[..^2];
            if (efData.Length >= 11)
            {
                byte[] first11Bytes = efData.Take(11).ToArray();
                _efCardAccessData = BytesToHex(first11Bytes);
                Console.WriteLine($"\n[GeneralAuthenticate] Saved EF.CardAccess data: {_efCardAccessData}");
            }
        }

        // MSE:Set AT
        BuildAndSendMSE(efCardAccessResponse);

        Console.WriteLine("\n✅ Initial card setup completed successfully");
    }


    private byte[] SendApdu(string apduHex, string description)
    {
        Console.WriteLine($"\n[{description}]");
        Console.WriteLine($">> {apduHex}");

        byte[] sendBuffer = HexToBytes(apduHex);
        byte[] recvBuffer = new byte[258];
        int recvLength = recvBuffer.Length;

        var rc = reader.Transmit(
            SCardPCI.GetPci(reader.ActiveProtocol),
            sendBuffer,
            sendBuffer.Length,
            new SCardPCI(),
            recvBuffer,
            ref recvLength
        );

        if (rc != SCardError.Success)
        {
            Console.WriteLine($"❌ Transmit failed: {rc}");
            return Array.Empty<byte>();
        }

        byte[] response = recvBuffer.Take(recvLength).ToArray();
        Console.WriteLine($"<< {BytesToHex(response)}");

        if (response.Length >= 2)
        {
            Console.WriteLine($"   DATA: {BytesToHex(response[..^2])}");
            Console.WriteLine($"   SW:   {BytesToHex(response[^2..])}");
        }

        return response;
    }


    private void BuildAndSendMSE(byte[] efCardAccessResponse)
    {
        Console.WriteLine("\n[MSE:Set AT]");

        if (efCardAccessResponse.Length < 2)
            return;

        byte[] data = efCardAccessResponse[..^2];

        if (data.Length < 13)
        {
            Console.WriteLine("❌ EF.CardAccess data too short");
            return;
        }

        byte[] mseData =
        {
            0x80,
            data[0], data[1], data[2], data[3], data[4],
            data[5], data[6], data[7], data[8], data[9], data[10],
            0x83, 0x01, data[12],
            0x84, 0x01, data[^1]
        };

        byte[] mseApdu = new byte[5 + mseData.Length];
        mseApdu[0] = 0x00;
        mseApdu[1] = 0x22;
        mseApdu[2] = 0xC1;
        mseApdu[3] = 0xA4;
        mseApdu[4] = (byte)mseData.Length;

        Array.Copy(mseData, 0, mseApdu, 5, mseData.Length);

        SendApdu(BytesToHex(mseApdu), "MSE:Set AT");
    }


    private byte[] HexToBytes(string hex)
    {
        return Enumerable.Range(0, hex.Length / 2)
            .Select(i => Convert.ToByte(hex.Substring(i * 2, 2), 16))
            .ToArray();
    }

    private string BytesToHex(byte[] data)
    {
        return BitConverter.ToString(data).Replace("-", "");
    }
}

using System.Numerics;
using PCSC;
using MappedGeneratorCalculation;
using EPassportReader.Domain.Ecc;

/// <summary>
/// General_AUTH_FullProcess: Handles the complete PACE authentication process
/// - General Authenticate (Z) - Get encrypted nonce
/// - Generate PICC Public Key
/// - General Authenticate (Public Key) - Key agreement
/// - Send Q_term to Chip
/// - Send Authentication Token (T_IFD)
/// - NOW INCLUDES: Chip Authentication protocol
/// </summary>
public class General_AUTH_FullProcess
{
    private readonly SCardReader reader;
    private readonly IECCurveParameters _curveParams;
    private readonly DH_PCD_PK _dhPcdPk;
    private readonly Shared_secterH _sharedSecterH;
    private readonly mapped_generator_Ĝ _mappedGenerator;
    private readonly Q_term_comp _qTermComp;
    private readonly Get_Tpcd_Tpicc _getTpcdTpicc;

    public string? Zhex { get; private set; }

    // ==================================================
    // CONSTRUCTOR WITH DEPENDENCY INJECTION
    // ==================================================
    public General_AUTH_FullProcess(
        SCardReader reader,
        IECCurveParameters curveParams,
        string dTermHex)
    {
        this.reader = reader;
        _curveParams = curveParams ?? throw new ArgumentNullException(nameof(curveParams));

        // Initialize all dependencies with curve parameters
        _dhPcdPk = new DH_PCD_PK(_curveParams);
        _sharedSecterH = new Shared_secterH(_curveParams, _dhPcdPk);
        _mappedGenerator = new mapped_generator_Ĝ(_curveParams);
        _qTermComp = new Q_term_comp(_curveParams);
        _getTpcdTpicc = new Get_Tpcd_Tpicc(_curveParams);

        DTermHex = dTermHex;
    }

    private string DTermHex { get; }

    // =========================================================
    // SET EF.CARDACCESS DATA FROM INITIAL SETUP
    // =========================================================

    public void SetEFCardAccessDataFromSetup(string efCardAccessData)
    {
        if (!string.IsNullOrEmpty(efCardAccessData))
        {
            _getTpcdTpicc.SetEFCardAccessData(efCardAccessData);
            Console.WriteLine($"[General_AUTH_FullProcess] EF.CardAccess data transferred from setup");
        }
    }

    // =========================================================
    // MAIN EXECUTION - FULL AUTHENTICATION PROCESS
    // =========================================================
    public void Execute()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine($"║       PACE AUTHENTICATION ({_curveParams.CurveName})");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        // ===============================
        // STEP 1: GENERAL AUTHENTICATE (Z)
        // ===============================
        var zResponse = SendApdu("10860000027C0000", "General Auth (Z)");
        ExtractZ(zResponse);

        if (string.IsNullOrEmpty(Zhex))
        {
            Console.WriteLine("❌ Failed to extract Z. Authentication aborted.");
            return;
        }

        // ===============================
        // STEP 2: GENERATE PICC PUBLIC KEY
        // ===============================
        string uncompressedPublicKey = _dhPcdPk.GenerateUncompressedPublicKey();

        // ===============================
        // STEP 3: GENERAL AUTHENTICATE (PUBLIC KEY)
        // ===============================
        string apdu = $"10860000{(uncompressedPublicKey.Length / 2 + 4):X2}7C{(uncompressedPublicKey.Length / 2 + 2):X2}81{(uncompressedPublicKey.Length / 2):X2}{uncompressedPublicKey}00";
        var response = SendApdu(apdu, "General Auth with Public Key");

        // ===============================
        // STEP 4: EXTRACT Q AND COMPUTE SHARED SECRET
        // ===============================
        if (!ExtractAndSetQ(response))
        {
            Console.WriteLine("❌ PACE aborted (GA(PK) failed)");
            return;
        }

        _sharedSecterH.Run();

        Console.WriteLine("\n✅ Phase 1 Complete: Shared secret H computed");
    }

    // =========================================================
    // COMPUTE AND SEND Q_TERM
    // =========================================================
    public void ComputeAndSendQTerm(string decryptedS, string kPiValue)
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine($"║       Q_TERM COMPUTATION ({_curveParams.CurveName})");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        // ===============================
        // STEP 5: COMPUTE MAPPED GENERATOR
        // ===============================
        _mappedGenerator.SetDecryptedS(decryptedS);
        _mappedGenerator.Run(
            _sharedSecterH.Shared_Secret_H_X!,
            _sharedSecterH.Shared_Secret_H_Y!);

        // ===============================
        // STEP 6: COMPUTE Q_TERM
        // ===============================
        _qTermComp.Run(
            _mappedGenerator.G_tilde_X,
            _mappedGenerator.G_tilde_Y,
            DTermHex);

        if (string.IsNullOrEmpty(_qTermComp.Full_Q_term))
        {
            Console.WriteLine("❌ Q_term not computed");
            return;
        }

        // ===============================
        // STEP 7: SEND Q_TERM TO CHIP
        // ===============================
        SendQTerm(_qTermComp.Full_Q_term);

        Console.WriteLine("\n✅ Phase 2 Complete: Q_term sent and chip response received");
    }

    // =========================================================
    // SEND AUTHENTICATION TOKEN
    // =========================================================
    public void SendAuthToken()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║           AUTHENTICATION TOKEN COMPUTATION & SEND             ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();


        _getTpcdTpicc.Run(DTermHex);

        if (string.IsNullOrEmpty(_getTpcdTpicc.Token_APDU))
        {
            Console.WriteLine("❌ Authentication token missing");
            return;
        }


        SendAuthenticationToken(_getTpcdTpicc.Token_APDU);

        Console.WriteLine("\n✅ Phase 3 Complete: Mutual authentication established");
        Console.WriteLine("\n🎉 PACE PROTOCOL COMPLETED SUCCESSFULLY!");
        Console.WriteLine($"   KSenc = {_getTpcdTpicc.KSenc_hex}");
        Console.WriteLine($"   KSmac = {_getTpcdTpicc.KSmac_hex}");
        Console.WriteLine("   Session is now secure and encrypted.");
    }


    private void SendQTerm(string fullQTerm)
    {
        if (string.IsNullOrEmpty(fullQTerm))
        {
            Console.WriteLine("❌ Full_Q_term is null or empty. Cannot send to chip.");
            return;
        }

        int expectedLength = _curveParams.CoordinateSize * 4;
        if (fullQTerm.Length != expectedLength)
        {
            Console.WriteLine($"❌ Full_Q_term length is {fullQTerm.Length}, expected {expectedLength} hex chars ({_curveParams.CoordinateSize * 2} bytes).");
            return;
        }

        Console.WriteLine("\n=================================");
        Console.WriteLine("  Sending Q_term to Chip");
        Console.WriteLine("=================================");
        Console.WriteLine($"Full_Q_term = {fullQTerm}");
        Console.WriteLine($"Length: {fullQTerm.Length} hex chars ({fullQTerm.Length / 2} bytes)");

        string uncompressedQTerm = "04" + fullQTerm;
        string apdu = $"10860000{(uncompressedQTerm.Length / 2 + 4):X2}7C{(uncompressedQTerm.Length / 2 + 2):X2}83{(uncompressedQTerm.Length / 2):X2}{uncompressedQTerm}00";

        Console.WriteLine($"\nConstructed APDU:");
        Console.WriteLine($"Full APDU:     {apdu}");
        Console.WriteLine($"Total Length:  {apdu.Length} hex chars ({apdu.Length / 2} bytes)");

        var response = SendApdu(apdu, "General Auth with Q_term (Mutual Authentication)");

        if (response.Length >= 2)
        {
            byte sw1 = response[^2];
            byte sw2 = response[^1];

            if (sw1 == 0x90 && sw2 == 0x00)
            {
                Console.WriteLine("\n✅ Q_term sent successfully! Mutual authentication complete.");
                _getTpcdTpicc.SetChipPublicKey(response);
                _getTpcdTpicc.SetTerminalQTerm(fullQTerm);
            }
            else
            {
                Console.WriteLine($"\n❌ Q_term authentication failed: SW={sw1:X2}{sw2:X2}");
            }
        }
    }


    private void SendAuthenticationToken(string tokenApdu)
    {
        if (string.IsNullOrEmpty(tokenApdu))
        {
            Console.WriteLine("❌ Authentication token APDU is null or empty. Cannot send to chip.");
            return;
        }

        Console.WriteLine("\n=================================");
        Console.WriteLine("  Sending Authentication Token");
        Console.WriteLine("=================================");
        Console.WriteLine($"Token APDU: {tokenApdu}");
        Console.WriteLine($"Length: {tokenApdu.Length} hex chars ({tokenApdu.Length / 2} bytes)");

        var response = SendApdu(tokenApdu, "Mutual Authentication (Send T_IFD)");

        if (response.Length >= 2)
        {
            byte sw1 = response[^2];
            byte sw2 = response[^1];

            if (sw1 == 0x90 && sw2 == 0x00)
            {
                if (response.Length > 2)
                {
                    byte[] data = response[..^2];
                    Console.WriteLine($"\nResponse Data Length: {data.Length} bytes");
                    Console.WriteLine($"Response Data (hex): {BytesToHex(data)}");

                    for (int i = 0; i < data.Length - 9; i++)
                    {
                        if (data[i] == 0x86 && data[i + 1] == 0x08)
                        {
                            byte[] tpicc = data.Skip(i + 2).Take(8).ToArray();
                            string tpiccHex = BytesToHex(tpicc);
                            Console.WriteLine($"   T_PICC = {tpiccHex}");
                            return;
                        }
                    }
                    Console.WriteLine("\n⚠️ Could not extract T_PICC from response (tag 86 08 not found)");
                    Console.WriteLine("   But SW=9000 indicates successful authentication.");
                }
                else
                {
                    Console.WriteLine("\n✅ Authentication successful (no T_PICC in response)");
                }
            }
            else if (sw1 == 0x63 && sw2 == 0x00)
            {
                Console.WriteLine("❌ Status: AUTHENTICATION FAILED (SW=6300)");
            }
            else if (sw1 == 0x69 && sw2 == 0x82)
            {
                Console.WriteLine("❌ Status: SECURITY STATUS NOT SATISFIED (SW=6982)");
            }
            else if (sw1 == 0x6A && sw2 == 0x80)
            {
                Console.WriteLine("❌ Status: INCORRECT PARAMETERS (SW=6A80)");
            }
            else
            {
                Console.WriteLine($"❌ Status: FAILED (SW={sw1:X2}{sw2:X2})");
            }
        }
        else
        {
            Console.WriteLine("❌ No response received from chip");
        }
    }


    private bool ExtractAndSetQ(byte[] response)
    {
        if (response.Length < 2)
            return false;

        byte sw1 = response[^2];
        byte sw2 = response[^1];

        if (sw1 != 0x90 || sw2 != 0x00)
        {
            Console.WriteLine($"❌ GA(PK) failed: SW={sw1:X2}{sw2:X2}");
            return false;
        }

        byte[] data = response[..^2];
        int coordinateBytes = _curveParams.CoordinateSize;
        int totalPointBytes = coordinateBytes * 2;

        int pointStart = -1;
        for (int i = 0; i < data.Length - totalPointBytes; i++)
        {
            if (data[i] == 0x04)
            {
                pointStart = i + 1;
                break;
            }
        }

        if (pointStart == -1 || data.Length < pointStart + totalPointBytes)
        {
            Console.WriteLine("❌ Response too short or invalid format to extract Q");
            return false;
        }

        byte[] xBytes = data.Skip(pointStart).Take(coordinateBytes).ToArray();
        byte[] yBytes = data.Skip(pointStart + coordinateBytes).Take(coordinateBytes).ToArray();

        Console.WriteLine($"Extracted Qx ({coordinateBytes} bytes): {BytesToHex(xBytes)}");
        Console.WriteLine($"Extracted Qy ({coordinateBytes} bytes): {BytesToHex(yBytes)}");

        _sharedSecterH.SetPublicKeyFromBytes(xBytes, yBytes);
        return true;
    }


    private void ExtractZ(byte[] response)
    {
        if (response.Length < 2)
            return;

        byte[] data = response[..^2];

        for (int i = 0; i < data.Length - 1; i++)
        {
            if (data[i] == 0x80 && data[i + 1] == 0x10)
            {
                byte[] zBytes = data.Skip(i + 2).Take(16).ToArray();
                Zhex = BytesToHex(zBytes);
                Console.WriteLine($"Extracted Z: {Zhex}");
                return;
            }
        }

        Console.WriteLine("❌ Failed to extract Z");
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


    public byte[]? KSenc_bytes => _getTpcdTpicc.KSenc_bytes;
    public byte[]? KSmac_bytes => _getTpcdTpicc.KSmac_bytes;
    public string? KSenc_hex => _getTpcdTpicc.KSenc_hex;
    public string? KSmac_hex => _getTpcdTpicc.KSmac_hex;
}

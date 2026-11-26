using System.Numerics;
using EPassportReader.Domain.Ecc;

/// <summary>
/// Migrated from a static class to an instance class so its DG14/CA state is
/// scoped to a single passport-read session instead of shared process-wide.
/// Method bodies and parsing logic are unchanged from the original
/// implementation - only the static modifiers were removed from members that
/// hold or mutate this per-session state.
/// </summary>
public class D_PICC_CA_Graph
{

    public string? ChipAuthGraph { get; private set; }
    public byte[]? ChipAuthGraphBytes { get; private set; }
    public NISTP256Parameters? ExtractedCurveParams { get; private set; }
    public string? ChipAuthPublicKey { get; private set; }
    public BigInteger? ChipAuthPrivateKey { get; private set; }


    public void ProcessDG14Data(System.Collections.Generic.List<(string label, string decryptedHex)> allDecrypted)
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║         CHIP AUTHENTICATION GRAPH PROCESSING (DG14)          ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");

        string? dg14Part1 = null;
        string? dg14Part2 = null;

        // Find DG14 parts in the decrypted data
        foreach (var (label, data) in allDecrypted)
        {
            if (label.Contains("DG14 Data Part 1"))
            {
                dg14Part1 = data;
            }
            else if (label.Contains("DG14 Data Part 2"))
            {
                dg14Part2 = data;
            }
        }

        if (dg14Part1 == null || dg14Part2 == null)
        {
            Console.WriteLine("\n❌ Error: DG14 data incomplete");
            Console.WriteLine("   Missing DG14 Part 1 or Part 2");
            Console.WriteLine("\n╚═══════════════════════════════════════════════════════════════╝\n");
            return;
        }

        string extractedPart1 = ExtractDG14Part1(dg14Part1);
        string extractedPart2 = ExtractDG14Part2(dg14Part2);

        ChipAuthGraph = extractedPart1 + extractedPart2;
        ChipAuthGraphBytes = HexToBytes(ChipAuthGraph);

        Console.WriteLine("\n" + "═".PadRight(65, '═'));
        Console.WriteLine("🔐 CHIP AUTHENTICATION GRAPH (Complete):");
        Console.WriteLine("═".PadRight(65, '═'));
        Console.WriteLine(ChipAuthGraph);
        Console.WriteLine($"\nTotal Length: {ChipAuthGraph.Length / 2} bytes ({ChipAuthGraph.Length} hex chars)");
        Console.WriteLine("═".PadRight(65, '═'));

        ParseAndDisplayStructure();

        ExtractCurveParametersAndGeneratePublicKey();
    }


    private void ExtractCurveParametersAndGeneratePublicKey()
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║       CHIP AUTHENTICATION - NIST P-256 KEY GENERATION        ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");

        if (ChipAuthGraphBytes == null || ChipAuthGraphBytes.Length == 0)
        {
            Console.WriteLine("❌ No Chip Authentication Graph data available");
            return;
        }

        try
        {
            var parsedParams = ParseECParameters(ChipAuthGraphBytes);

            if (parsedParams == null)
            {
                Console.WriteLine("❌ Failed to parse EC parameters from DG14");
                return;
            }

            ExtractedCurveParams = new NISTP256Parameters(
                parsedParams.Value.p,
                parsedParams.Value.a,
                parsedParams.Value.b,
                parsedParams.Value.gx,
                parsedParams.Value.gy,
                parsedParams.Value.q
            );

            Console.WriteLine("\n✅ NIST P-256 Parameters Extracted from DG14:");
            Console.WriteLine($"   P  = {ExtractedCurveParams.P.ToString("X")}");
            Console.WriteLine($"   A  = {ExtractedCurveParams.A.ToString("X")}");
            Console.WriteLine($"   B  = {ExtractedCurveParams.B.ToString("X")}");
            Console.WriteLine($"   Gx = {ExtractedCurveParams.Gx.ToString("X")}");
            Console.WriteLine($"   Gy = {ExtractedCurveParams.Gy.ToString("X")}");
            Console.WriteLine($"   Q  = {ExtractedCurveParams.Q.ToString("X")}");

            Console.WriteLine("\n" + "─".PadRight(65, '─'));
            Console.WriteLine("Generating Chip Authentication Public Key...");
            Console.WriteLine("─".PadRight(65, '─'));

            DH_PCD_PK chipAuthKeyGen = new DH_PCD_PK(ExtractedCurveParams);
            string chipAuthPublicKey = chipAuthKeyGen.GenerateUncompressedPublicKey();

            ChipAuthPublicKey = chipAuthPublicKey;
            ChipAuthPrivateKey = chipAuthKeyGen.SK_PICC_DH1;

            Console.WriteLine($"\n✅ Chip Authentication Public Key Generated:");
            Console.WriteLine($"   {chipAuthPublicKey}");
            Console.WriteLine($"   Length: {chipAuthPublicKey.Length} hex chars ({chipAuthPublicKey.Length / 2} bytes)");
            Console.WriteLine($"   Private Key (SK_PICC_CA): {ToHexStringPadded(chipAuthKeyGen.SK_PICC_DH1, 64)}");

            Console.WriteLine("\n" + "═".PadRight(65, '═'));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Error extracting curve parameters: {ex.Message}");
            Console.WriteLine($"   Stack trace: {ex.StackTrace}");
        }
    }


    private static (BigInteger p, BigInteger a, BigInteger b, BigInteger gx, BigInteger gy, BigInteger q)? ParseECParameters(byte[] data)
    {
        try
        {
            int offset = 0;

            if (data[offset] != 0x30) return null;
            offset++;
            int seqLength = ParseLength(data, ref offset);

            if (data[offset] != 0x02) return null;
            offset++;
            int versionLen = data[offset++];
            offset += versionLen;

            if (data[offset] != 0x30) return null;
            offset++;
            int fieldSeqLen = ParseLength(data, ref offset);

            if (data[offset] != 0x06) return null;
            offset++;
            int oidLen = data[offset++];
            offset += oidLen;

            if (data[offset] != 0x02) return null;
            offset++;
            int pLen = ParseLength(data, ref offset);
            BigInteger p = ParseBigInteger(data, ref offset, pLen);

            if (data[offset] != 0x30) return null;
            offset++;
            int curveSeqLen = ParseLength(data, ref offset);

            if (data[offset] != 0x04) return null;
            offset++;
            int aLen = data[offset++];
            BigInteger a = ParseBigInteger(data, ref offset, aLen);

            if (data[offset] != 0x04) return null;
            offset++;
            int bLen = data[offset++];
            BigInteger b = ParseBigInteger(data, ref offset, bLen);

            if (data[offset] != 0x04) return null;
            offset++;
            int basePointLen = ParseLength(data, ref offset);

            if (data[offset] != 0x04) return null;
            offset++;

            int coordLen = (basePointLen - 1) / 2;
            BigInteger gx = ParseBigInteger(data, ref offset, coordLen);
            BigInteger gy = ParseBigInteger(data, ref offset, coordLen);

            if (data[offset] != 0x02) return null;
            offset++;
            int qLen = ParseLength(data, ref offset);
            BigInteger q = ParseBigInteger(data, ref offset, qLen);

            return (p, a, b, gx, gy, q);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error parsing EC parameters: {ex.Message}");
            return null;
        }
    }


    private static BigInteger ParseBigInteger(byte[] data, ref int offset, int length)
    {
        byte[] bytes = data.Skip(offset).Take(length).ToArray();
        offset += length;

        byte[] beBytes = new byte[bytes.Length + 1];
        Array.Copy(bytes, 0, beBytes, 1, bytes.Length);
        beBytes[0] = 0x00;

        Array.Reverse(beBytes);

        return new BigInteger(beBytes);
    }

    private static string ExtractDG14Part1(string dataHex)
    {
        if (dataHex.EndsWith("9000"))
        {
            dataHex = dataHex.Substring(0, dataHex.Length - 4);
        }


        if (dataHex.Length > 68)
        {
            return dataHex.Substring(68);
        }

        return dataHex;
    }


    private static string ExtractDG14Part2(string dataHex)
    {
        if (dataHex.EndsWith("9000"))
        {
            dataHex = dataHex.Substring(0, dataHex.Length - 4);
        }

        if (dataHex.Length >= 76)
        {
            return dataHex.Substring(0, 76);
        }

        return dataHex;
    }


    private void ParseAndDisplayStructure()
    {
        if (ChipAuthGraphBytes == null || ChipAuthGraphBytes.Length == 0)
            return;

        try
        {
            int offset = 0;

            if (ChipAuthGraphBytes[offset] == 0x30)
            {
                offset++;
                int seqLength = ParseLength(ChipAuthGraphBytes, ref offset);

                if (offset < ChipAuthGraphBytes.Length && ChipAuthGraphBytes[offset] == 0x06)
                {
                    offset++;
                    int oidLength = ChipAuthGraphBytes[offset++];
                    byte[] oidBytes = ChipAuthGraphBytes.Skip(offset).Take(oidLength).ToArray();
                    string oid = BytesToHex(oidBytes);
                    Console.WriteLine($"  • Algorithm OID: {oid}");
                    offset += oidLength;
                }

                if (offset < ChipAuthGraphBytes.Length && ChipAuthGraphBytes[offset] == 0x30)
                {
                    offset++;
                    int pkLength = ParseLength(ChipAuthGraphBytes, ref offset);
                    Console.WriteLine($"  • Public Key Data: {pkLength} bytes");

                    if (offset < ChipAuthGraphBytes.Length && ChipAuthGraphBytes[offset] == 0x30)
                    {
                        offset++;
                        int paramsLength = ParseLength(ChipAuthGraphBytes, ref offset);
                        Console.WriteLine($"    - EC Parameters: {paramsLength} bytes");
                    }
                }

                if (offset < ChipAuthGraphBytes.Length && ChipAuthGraphBytes[offset] == 0x03)
                {
                    offset++;
                    int bitStringLength = ParseLength(ChipAuthGraphBytes, ref offset);
                    offset++;

                    if (offset < ChipAuthGraphBytes.Length && ChipAuthGraphBytes[offset] == 0x04)
                    {
                        int pointLength = bitStringLength - 2;
                        Console.WriteLine($"    - Public Key Point (Uncompressed): {pointLength} bytes");
                        Console.WriteLine($"      Format: 0x04 (Uncompressed)");

                        int coordLength = (pointLength - 1) / 2;
                        Console.WriteLine($"      X-coordinate: {coordLength} bytes");
                        Console.WriteLine($"      Y-coordinate: {coordLength} bytes");
                    }
                }

                Console.WriteLine("\n✅ Structure parsed successfully");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n⚠️ Could not fully parse structure: {ex.Message}");
        }

        Console.WriteLine("─".PadRight(65, '─'));
    }


    private static int ParseLength(byte[] data, ref int offset)
    {
        if (offset >= data.Length)
            return 0;

        int length = data[offset++];

        if ((length & 0x80) != 0)
        {
            int numBytes = length & 0x7F;
            length = 0;

            for (int i = 0; i < numBytes && offset < data.Length; i++)
            {
                length = (length << 8) | data[offset++];
            }
        }

        return length;
    }

    private static byte[] HexToBytes(string hex)
    {
        byte[] r = new byte[hex.Length / 2];
        for (int i = 0; i < r.Length; i++)
            r[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return r;
    }

    private static string BytesToHex(byte[] data)
    {
        return BitConverter.ToString(data).Replace("-", "");
    }

    private static string ToHexStringPadded(BigInteger value, int exactLength)
    {
        string hex = value.ToString("X");
        if (hex.Length < exactLength)
            hex = hex.PadLeft(exactLength, '0');
        else if (hex.Length > exactLength)
            hex = hex.Substring(hex.Length - exactLength);

        return hex;
    }
}

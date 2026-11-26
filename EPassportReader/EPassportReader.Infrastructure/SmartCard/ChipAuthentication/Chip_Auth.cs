using System.Numerics;
using EPassportReader.Domain.Ecc;

/// <summary>
/// Migrated from a static class to an instance class so its CA session keys
/// (KSenc_CA/KSmac_CA) are scoped to a single passport-read session instead
/// of shared process-wide. Method bodies and the CA key-agreement logic are
/// unchanged from the original implementation - only the static modifiers
/// were removed from members that hold or mutate this per-session state.
/// </summary>
public class Chip_Auth
{

    public byte[]? KSenc_CA { get; private set; }
    public byte[]? KSmac_CA { get; private set; }


    public void ProcessDG14AndRunCA(
        List<(string label, string decryptedHex)> allDecrypted,
        SM_APDU smApdu,
        string chipAuthPublicKey,
        BigInteger chipAuthPrivateKey,
        IECCurveParameters curveParams)
    {
        string? pkPiccCaHex = ExtractPK_PICC_CA(allDecrypted);
        if (pkPiccCaHex == null)
        {
            Console.WriteLine("❌ Failed to extract PK_PICC_CA");
            return;
        }

        PrintPublicKey(pkPiccCaHex);
        smApdu.SendChipAuthentication(chipAuthPublicKey);


        ComputeChipAuthSharedSecret(pkPiccCaHex, chipAuthPrivateKey, curveParams);
    }


    private void ComputeChipAuthSharedSecret(
        string pkPiccCaHex,
        BigInteger chipAuthPrivateKey,
        IECCurveParameters curveParams)
    {
        Console.WriteLine("\n");
        Console.WriteLine("╔═══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║       CHIP AUTHENTICATION - SHARED SECRET COMPUTATION        ║");
        Console.WriteLine("╚═══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        byte[] pkBytes = HexToBytes(pkPiccCaHex);

        if (pkBytes[0] != 0x04 || pkBytes.Length != 65)
        {
            Console.WriteLine("❌ Invalid public key format");
            return;
        }

        byte[] xBytes = pkBytes.Skip(1).Take(32).ToArray();
        byte[] yBytes = pkBytes.Skip(33).Take(32).ToArray();

        BigInteger qx = new BigInteger(xBytes.Reverse().Concat(new byte[] { 0 }).ToArray());
        BigInteger qy = new BigInteger(yBytes.Reverse().Concat(new byte[] { 0 }).ToArray());

        Console.WriteLine($"Chip's Public Key Q_PICC_CA:");
        Console.WriteLine($"  Qx = {BytesToHex(xBytes)}");
        Console.WriteLine($"  Qy = {BytesToHex(yBytes)}");
        Console.WriteLine();

        Console.WriteLine($"Terminal's Private Key d_PCD_CA:");
        string dHex = chipAuthPrivateKey.ToString("X");
        if (dHex.Length < 64) dHex = dHex.PadLeft(64, '0');
        Console.WriteLine($"  d = {dHex}");
        Console.WriteLine();

        Console.WriteLine("Computing Shared Secret Z = d_PCD_CA × Q_PICC_CA...");
        KSenc_KSmac chipAuthKdf = new KSenc_KSmac(curveParams);
        chipAuthKdf.ComputeFromKeys(chipAuthPrivateKey, qx, qy);

        KSenc_CA = chipAuthKdf.KSenc_bytes;
        KSmac_CA = chipAuthKdf.KSmac_bytes;

        Console.WriteLine("\n✅ Chip Authentication Shared Secret Computed");
        Console.WriteLine($"   KSenc_CA stored: {chipAuthKdf.KSenc_hex}");
        Console.WriteLine($"   KSmac_CA stored: {chipAuthKdf.KSmac_hex}");
        Console.WriteLine("════════════════════════════════════════════════════════════════");
    }


    private static string? ExtractPK_PICC_CA(
        List<(string label, string decryptedHex)> allDecrypted)
    {
        string? dg14Part2 = null;

        foreach (var (label, data) in allDecrypted)
        {
            if (label.Contains("DG14 Data Part 2"))
            {
                dg14Part2 = data;
                break;
            }
        }

        if (string.IsNullOrEmpty(dg14Part2))
            return null;

        if (dg14Part2.EndsWith("9000"))
            dg14Part2 = dg14Part2[..^4];

        int startByteIndex = 42;
        int startCharIndex = (startByteIndex - 1) * 2;
        int lengthChars = 65 * 2;

        if (dg14Part2.Length < startCharIndex + lengthChars)
            return null;

        return dg14Part2.Substring(startCharIndex, lengthChars);
    }


    private static void PrintPublicKey(string pkHex)
    {
        byte[] pkBytes = HexToBytes(pkHex);

        Console.WriteLine("\n════════════════════════════════════════════════════");
        Console.WriteLine(" PK_PICC_CA (Chip Authentication Public Key)");
        Console.WriteLine("════════════════════════════════════════════════════");
        Console.WriteLine(pkHex);
        Console.WriteLine($"Length: {pkBytes.Length} bytes");

        if (pkBytes[0] != 0x04)
        {
            Console.WriteLine("⚠️ Not an uncompressed EC point");
            return;
        }

        byte[] x = pkBytes.Skip(1).Take(32).ToArray();
        byte[] y = pkBytes.Skip(33).Take(32).ToArray();

        Console.WriteLine("\nX-coordinate:");
        Console.WriteLine(BytesToHex(x));

        Console.WriteLine("\nY-coordinate:");
        Console.WriteLine(BytesToHex(y));

        Console.WriteLine("\n✅ Valid NIST P-256 public key");
        Console.WriteLine("════════════════════════════════════════════════════");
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

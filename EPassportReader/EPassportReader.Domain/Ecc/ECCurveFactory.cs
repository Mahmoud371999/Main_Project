
namespace EPassportReader.Domain.Ecc;

public static class ECCurveFactory
{
    private const string BRAINPOOL_P192R1_PREFIX = "0A04007F00070202040202";
    private const string NIST_P256_PREFIX = "0A04007F00070202020202";

    /// <summary>Detects the EC curve a chip's EF.CardAccess declares for PACE and returns its parameters, defaulting to BrainpoolP192r1 if the identifier is unrecognized.</summary>
    public static IECCurveParameters CreateFromEFCardAccess(string efCardAccessData)
    {
        if (string.IsNullOrEmpty(efCardAccessData))
        {
            throw new ArgumentException("EF.CardAccess data cannot be null or empty", nameof(efCardAccessData));
        }

        string normalized = efCardAccessData.Replace(" ", "").Replace("-", "").ToUpperInvariant();

        Console.WriteLine($"[ECCurveFactory] Detecting curve from EF.CardAccess: {normalized}");

        if (normalized.StartsWith(BRAINPOOL_P192R1_PREFIX))
        {
            Console.WriteLine($"[ECCurveFactory] ✅ Detected: BrainpoolP192r1 (192-bit, 24-byte coordinates)");
            return new BrainpoolP192r1Parameters();
        }

        if (normalized.StartsWith(NIST_P256_PREFIX))
        {
            Console.WriteLine($"[ECCurveFactory] ✅ Detected: NIST P-256 (256-bit, 32-byte coordinates)");
            return new NISTP256Parameters();
        }

        Console.WriteLine($"[ECCurveFactory] ⚠️ Unknown curve identifier, defaulting to BrainpoolP192r1");
        return new BrainpoolP192r1Parameters();
    }

    /// <summary>Returns the fixed terminal ephemeral private key (d_term) used for the given curve, matching the original implementation's hardcoded value.</summary>
    public static string GetDefaultDTermHex(IECCurveParameters curveParams)
    {
        if (curveParams is BrainpoolP192r1Parameters)
        {
            return "19C2011989606154AB5BE61C417BE0AA987FAE65BBC634B0";
        }
        else if (curveParams is NISTP256Parameters)
        {
            return "C9AFA9D845BA75166B5C215767B1D6934E50C3DB36E89B127B8A622B120F6721";
        }
        else
        {
            throw new NotSupportedException($"No default d_term for curve: {curveParams.CurveName}");
        }
    }
}

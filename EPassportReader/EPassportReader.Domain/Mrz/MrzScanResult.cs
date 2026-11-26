namespace EPassportReader.Domain.Mrz;

/// <summary>
/// Result of a completed MRZ scan: the two raw MRZ lines plus the values
/// derived from line 2 for PACE key establishment (K_seed and Kπ).
/// </summary>
public class MrzScanResult
{
    public required string Line1 { get; init; }
    public required string Line2 { get; init; }
    public required string KSeedHex { get; init; }
    public required string KPiHex { get; init; }
}

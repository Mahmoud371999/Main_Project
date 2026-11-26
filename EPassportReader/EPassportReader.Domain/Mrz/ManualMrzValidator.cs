using EPassportReader.Domain.Exceptions;

namespace EPassportReader.Domain.Mrz;

/// <summary>
/// Validates and normalizes MRZ lines typed in by a caller, since unlike the
/// OCR scan they have not come from the reader hardware.
/// </summary>
public static class ManualMrzValidator
{
    private const int Td3LineLength = 44;

    public static (string Line1, string Line2) Normalize(string? line1, string? line2)
    {
        return (NormalizeLine(line1, "MRZ1"), NormalizeLine(line2, "MRZ2"));
    }

    private static string NormalizeLine(string? line, string name)
    {
        string value = (line ?? string.Empty).Trim().ToUpperInvariant();

        if (value.Length == 0)
            throw new InvalidMrzException($"{name} is required.");

        if (value.Length != Td3LineLength)
            throw new InvalidMrzException($"{name} must be exactly {Td3LineLength} characters (got {value.Length}).");

        foreach (char c in value)
        {
            bool allowed = c == '<' || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
            if (!allowed)
                throw new InvalidMrzException($"{name} may only contain A-Z, 0-9 and '<'.");
        }

        return value;
    }
}

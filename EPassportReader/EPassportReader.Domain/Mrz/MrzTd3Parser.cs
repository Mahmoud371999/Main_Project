namespace EPassportReader.Domain.Mrz;

/// <summary>
/// The individual fields decoded from a TD3 (2-line, 44-char) MRZ, per
/// ICAO 9303. One instance per successful <see cref="MrzTd3Parser.Parse"/>
/// call.
/// </summary>
public class MrzTd3Fields
{
    public required string DocumentType { get; init; }
    public required string IssuingState { get; init; }
    public required string Surname { get; init; }
    public required string GivenNames { get; init; }
    public required string DocumentNumber { get; init; }
    public required string Nationality { get; init; }
    public required string DateOfBirth { get; init; }
    public required string Sex { get; init; }
    public required string DateOfExpiry { get; init; }
}

/// <summary>
/// Parses the two raw MRZ lines captured during the MRZ scan into individual
/// TD3 fields for the per-field API endpoints. Line 2 is fixed-width per
/// ICAO 9303 and has proven reliable across real passports, so its fields
/// (document number, nationality, dates, sex, personal number) are read by
/// fixed offset. Line 1's name field is not: the issuing-state prefix that
/// precedes the surname was observed to vary in length on real hardware, so
/// its start is located by searching for the issuing-state code instead of
/// assuming a fixed offset (see <see cref="ExtractNameField"/>).
/// </summary>
public static class MrzTd3Parser
{
    public static MrzTd3Fields Parse(string line1, string line2)
    {
        if (line1.Length < 44)
            throw new ArgumentException("TD3 MRZ line 1 must be at least 44 characters.", nameof(line1));
        if (line2.Length < 44)
            throw new ArgumentException("TD3 MRZ line 2 must be at least 44 characters.", nameof(line2));

        string documentType = line1.Substring(0, 1);

        string documentNumber = StripFiller(line2.Substring(0, 9));
        string nationality = line2.Substring(10, 3);
        string dateOfBirth = FormatDate(line2.Substring(13, 6));
        string sex = line2.Substring(20, 1);
        string dateOfExpiry = FormatDate(line2.Substring(21, 6));

        string issuingState = nationality;
        string nameField = ExtractNameField(line1, issuingState);

        string[] nameParts = nameField.Split("<<", 2, StringSplitOptions.None);
        string surname = StripFiller(nameParts[0]);
        string givenNames = nameParts.Length > 1
            ? string.Join(" ", nameParts[1].Split('<', StringSplitOptions.RemoveEmptyEntries))
            : string.Empty;

        return new MrzTd3Fields
        {
            DocumentType = documentType,
            IssuingState = issuingState,
            Surname = surname,
            GivenNames = givenNames,
            DocumentNumber = documentNumber,
            Nationality = nationality,
            DateOfBirth = dateOfBirth,
            Sex = sex,
            DateOfExpiry = dateOfExpiry
        };
    }

    /// <summary>
    /// Locates the start of the name field in MRZ line 1 by searching for the
    /// issuing-state code within the first characters of the line, rather
    /// than assuming it always sits at a fixed offset. A real-hardware bug
    /// showed the document-type/issuing-code prefix length is not always
    /// constant, which previously caused the first letters of the surname to
    /// be cut off; falling back to offset 5 preserves the original behavior
    /// if the code cannot be found.
    /// </summary>
    private static string ExtractNameField(string line1, string issuingState)
    {
        int searchWindowLength = Math.Min(line1.Length, 10);
        int codeIndex = line1.Substring(0, searchWindowLength).IndexOf(issuingState, StringComparison.Ordinal);

        int nameStart = codeIndex >= 0 ? codeIndex + issuingState.Length : 5;

        return line1.Substring(nameStart);
    }

    private static string StripFiller(string value) => value.TrimEnd('<');

    /// <summary>Converts an MRZ YYMMDD date into DD/MM/YY for display.</summary>
    private static string FormatDate(string yymmdd)
    {
        string yy = yymmdd.Substring(0, 2);
        string mm = yymmdd.Substring(2, 2);
        string dd = yymmdd.Substring(4, 2);
        return $"{dd}/{mm}/{yy}";
    }
}

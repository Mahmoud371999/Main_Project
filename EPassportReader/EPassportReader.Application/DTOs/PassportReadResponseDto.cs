namespace EPassportReader.Application.DTOs;

/// <summary>The MVP's public read result: raw MRZ lines plus DG1/DG2, and nothing from the internal Chip Authentication/EF.SOD steps.</summary>
public class PassportReadResponseDto
{
    public required MrzDto Mrz { get; init; }

    public required DataGroupDto DataGroup1 { get; init; }

    public required DataGroupDto DataGroup2 { get; init; }
}

public class MrzDto
{
    public required string Line1 { get; init; }
    public required string Line2 { get; init; }
}

public class DataGroupDto
{
    public required bool Available { get; init; }

    public required int LengthBytes { get; init; }

    public required byte[] Raw { get; init; }
}

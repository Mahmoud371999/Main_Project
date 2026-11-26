using EPassportReader.Domain.Passport;

namespace EPassportReader.Application.DTOs;

public static class PassportReadResultMapper
{
    public static PassportReadResponseDto ToDto(this PassportReadResult result)
    {
        return new PassportReadResponseDto
        {
            Mrz = new MrzDto
            {
                Line1 = result.MrzLine1,
                Line2 = result.MrzLine2
            },
            DataGroup1 = ToDataGroupDto(result.DataGroup1),
            DataGroup2 = ToDataGroupDto(result.DataGroup2)
        };
    }

    private static DataGroupDto ToDataGroupDto(byte[] raw) => new()
    {
        Available = raw.Length > 0,
        LengthBytes = raw.Length,
        Raw = raw
    };
}

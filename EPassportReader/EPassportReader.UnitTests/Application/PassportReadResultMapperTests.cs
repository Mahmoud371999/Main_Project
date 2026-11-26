using System.Text;
using EPassportReader.Application.DTOs;
using EPassportReader.Domain.Passport;
using Xunit;

namespace EPassportReader.UnitTests.Application;

public class PassportReadResultMapperTests
{
    [Fact]
    public void ToDto_MapsMrzLinesAndDataGroupsCorrectly()
    {
        var result = new PassportReadResult
        {
            MrzLine1 = "P<UTOERIKSSON<<ANNA<MARIA<<<<<<<<<<<<<<<<<<<",
            MrzLine2 = "L898902C36UTO6908061F9406236ZE184226B<<<<<10",
            DataGroup1 = Encoding.ASCII.GetBytes("dg1-data"),
            DataGroup2 = Encoding.ASCII.GetBytes("dg2-photo-bytes")
        };

        PassportReadResponseDto dto = result.ToDto();

        Assert.Equal(result.MrzLine1, dto.Mrz.Line1);
        Assert.Equal(result.MrzLine2, dto.Mrz.Line2);

        Assert.True(dto.DataGroup1.Available);
        Assert.Equal(result.DataGroup1.Length, dto.DataGroup1.LengthBytes);
        Assert.Equal(result.DataGroup1, dto.DataGroup1.Raw);

        Assert.True(dto.DataGroup2.Available);
        Assert.Equal(result.DataGroup2.Length, dto.DataGroup2.LengthBytes);
        Assert.Equal(result.DataGroup2, dto.DataGroup2.Raw);
    }

    [Fact]
    public void ToDto_EmptyDataGroup_IsMarkedNotAvailable()
    {
        var result = new PassportReadResult
        {
            MrzLine1 = "line1",
            MrzLine2 = "line2",
            DataGroup1 = Array.Empty<byte>(),
            DataGroup2 = Array.Empty<byte>()
        };

        PassportReadResponseDto dto = result.ToDto();

        Assert.False(dto.DataGroup1.Available);
        Assert.Equal(0, dto.DataGroup1.LengthBytes);
        Assert.False(dto.DataGroup2.Available);
        Assert.Equal(0, dto.DataGroup2.LengthBytes);
    }
}

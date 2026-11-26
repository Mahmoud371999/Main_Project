using System.Security.Cryptography;
using System.Text;
using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.SmartCard;
using EPassportReader.Infrastructure.Configuration;
using EPassportReader.Infrastructure.Mrz;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace EPassportReader.UnitTests.Infrastructure;

public class SerialPortMrzReaderTests
{
    private static SerialPortMrzReader CreateReader()
    {
        var settings = new Mock<IReaderSettingsStore>();
        settings.Setup(s => s.Current).Returns(ReaderSelection.None);

        return new(Options.Create(new MrzReaderOptions()), settings.Object, NullLogger<SerialPortMrzReader>.Instance);
    }

    [Fact]
    public void ProcessMrz_DerivesKSeedAndKPi_UsingIcaoAlgorithm()
    {
        // Classic ICAO 9303 Part 11 Appendix D worked-example MRZ (TD3 format).
        const string line1 = "P<UTOERIKSSON<<ANNA<MARIA<<<<<<<<<<<<<<<<<<<";
        const string line2 = "L898902C36UTO6908061F9406236ZE184226B<<<<<10";

        // Independently reconstruct the expected values via the documented
        // algorithm (substring extraction + SHA-1, then SHA-1 of that plus
        // counter 00000003, truncated to 16 bytes) using .NET's own SHA1
        // implementation directly - not by re-invoking the method under test.
        string documentNumberAndCheck = line2.Substring(0, 10);
        string dobAndCheck = line2.Substring(13, 7);
        string expiryAndCheck = line2.Substring(21, 7);
        string mrzInfo = documentNumberAndCheck + dobAndCheck + expiryAndCheck;

        using SHA1 sha1 = SHA1.Create();
        byte[] kSeedBytes = sha1.ComputeHash(Encoding.UTF8.GetBytes(mrzInfo));
        string expectedKSeedHex = Convert.ToHexString(kSeedBytes).ToLowerInvariant();

        byte[] kSeedPlusCounter = kSeedBytes.Concat(new byte[] { 0, 0, 0, 3 }).ToArray();
        byte[] kPiFull = sha1.ComputeHash(kSeedPlusCounter);
        string expectedKPiHex = Convert.ToHexString(kPiFull[..16]).ToLowerInvariant();

        SerialPortMrzReader reader = CreateReader();

        var result = reader.ProcessMrz(line1, line2);

        Assert.Equal(line1, result.Line1);
        Assert.Equal(line2, result.Line2);
        Assert.Equal(expectedKSeedHex, result.KSeedHex.ToLowerInvariant());
        Assert.Equal(expectedKPiHex, result.KPiHex.ToLowerInvariant());
    }

    [Fact]
    public void ProcessMrz_SecondLineTooShort_ThrowsOcrReadException()
    {
        SerialPortMrzReader reader = CreateReader();

        Assert.Throws<OcrReadException>(() => reader.ProcessMrz("line1", "tooshort"));
    }
}

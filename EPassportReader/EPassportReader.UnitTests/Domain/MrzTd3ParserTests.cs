using EPassportReader.Domain.Mrz;
using Xunit;

namespace EPassportReader.UnitTests.Domain;

public class MrzTd3ParserTests
{
    // Real MRZ pair exactly as supplied by the physical OCR scanner during
    // hardware testing - line 1's second character is genuinely 'P' on this
    // device's output (not the ICAO-standard '<' filler), which is why this
    // test uses the literal scanned string rather than an idealized one.
    private const string Line1 = "PPJORTHAWABYEH<<NIHAD<MOSA<AHMAD<<<<<<<<<<<<";
    private const string Line2 = "W0005153<4JOR7701085M30121099771000005<<<<34";

    [Fact]
    public void Parse_RealWorldTd3Mrz_ExtractsAllFieldsCorrectly()
    {
        MrzTd3Fields fields = MrzTd3Parser.Parse(Line1, Line2);

        Assert.Equal("P", fields.DocumentType);
        Assert.Equal("JOR", fields.IssuingState);
        Assert.Equal("THAWABYEH", fields.Surname);
        Assert.Equal("NIHAD MOSA AHMAD", fields.GivenNames);
        Assert.Equal("W0005153", fields.DocumentNumber);
        Assert.Equal("JOR", fields.Nationality);
        Assert.Equal("08/01/77", fields.DateOfBirth);
        Assert.Equal("M", fields.Sex);
        Assert.Equal("10/12/30", fields.DateOfExpiry);
    }

    [Fact]
    public void Parse_LineTooShort_Throws()
    {
        Assert.Throws<ArgumentException>(() => MrzTd3Parser.Parse("short", Line2));
        Assert.Throws<ArgumentException>(() => MrzTd3Parser.Parse(Line1, "short"));
    }

    [Fact]
    public void Parse_WhenLine1PrefixBeforeIssuingCodeIsLongerThanUsual_StillExtractsCorrectSurname()
    {
        // Synthetic (not real-scanned) case, constructed to reproduce a bug
        // seen on a different real passport: its line 1 prefix before the
        // issuing-state code was longer than the 2 bytes seen elsewhere
        // (here, "PZZZ" instead of "PP" or the ICAO-standard "P<"). Fixed-
        // offset slicing at position 5 previously grabbed the trailing "OR"
        // of "JOR" into the surname ("ORTHAWABYEH" instead of "THAWABYEH").
        // This pins the fix: the name field is now located by finding the
        // issuing-state code itself, wherever it actually sits.
        const string line1WithLongerPrefix = "PZZZJORTHAWABYEH<<NIHAD<MOSA<AHMAD<<<<<<<<<<<<";

        MrzTd3Fields fields = MrzTd3Parser.Parse(line1WithLongerPrefix, Line2);

        Assert.Equal("THAWABYEH", fields.Surname);
        Assert.Equal("NIHAD MOSA AHMAD", fields.GivenNames);
    }
}

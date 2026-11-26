using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.Mrz;
using Xunit;

namespace EPassportReader.UnitTests.Domain;

public class ManualMrzValidatorTests
{
    private const string Line1 = "P<UTOERIKSSON<<ANNA<MARIA<<<<<<<<<<<<<<<<<<<";
    private const string Line2 = "L898902C36UTO7408122F1204159ZE184226B<<<<<10";

    [Fact]
    public void Normalize_ValidLines_ReturnsThemUnchanged()
    {
        var (l1, l2) = ManualMrzValidator.Normalize(Line1, Line2);

        Assert.Equal(Line1, l1);
        Assert.Equal(Line2, l2);
    }

    [Fact]
    public void Normalize_LowercaseAndSurroundingSpaces_AreNormalized()
    {
        var (l1, l2) = ManualMrzValidator.Normalize("  " + Line1.ToLowerInvariant() + " ", Line2.ToLowerInvariant());

        Assert.Equal(Line1, l1);
        Assert.Equal(Line2, l2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_MissingLine_Throws(string? missing)
    {
        Assert.Throws<InvalidMrzException>(() => ManualMrzValidator.Normalize(missing, Line2));
        Assert.Throws<InvalidMrzException>(() => ManualMrzValidator.Normalize(Line1, missing));
    }

    [Fact]
    public void Normalize_WrongLength_Throws()
    {
        Assert.Throws<InvalidMrzException>(() => ManualMrzValidator.Normalize(Line1[..43], Line2));
        Assert.Throws<InvalidMrzException>(() => ManualMrzValidator.Normalize(Line1, Line2 + "<"));
    }

    [Fact]
    public void Normalize_InvalidCharacter_Throws()
    {
        string bad = Line2.Remove(5, 1).Insert(5, "-");

        var ex = Assert.Throws<InvalidMrzException>(() => ManualMrzValidator.Normalize(Line1, bad));
        Assert.Equal("INVALID_MRZ", ex.ErrorCode);
    }
}

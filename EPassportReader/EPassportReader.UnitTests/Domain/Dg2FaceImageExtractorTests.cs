using EPassportReader.Domain.Passport;
using Xunit;

namespace EPassportReader.UnitTests.Domain;

public class Dg2FaceImageExtractorTests
{
    [Fact]
    public void TryExtractImage_JpegPresent_ExtractsFromSoiToEoi()
    {
        byte[] tlvPrefix = { 0x75, 0x82, 0x01, 0x23, 0x7F, 0x61, 0x01, 0x01 }; // arbitrary non-image TLV bytes
        byte[] jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0xFF, 0xD9 }; // fake but well-formed SOI..EOI
        byte[] trailingJunk = { 0x00, 0x00 };

        byte[] dg2Raw = tlvPrefix.Concat(jpeg).Concat(trailingJunk).ToArray();

        bool found = Dg2FaceImageExtractor.TryExtractImage(dg2Raw, out byte[] imageBytes, out string contentType);

        Assert.True(found);
        Assert.Equal("image/jpeg", contentType);
        Assert.Equal(jpeg, imageBytes);
    }

    [Fact]
    public void TryExtractImage_JpegWithoutEoi_ExtractsFromSoiToEndOfBuffer()
    {
        byte[] tlvPrefix = { 0x75, 0x82, 0x01, 0x23 };
        byte[] jpegNoEoi = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };

        byte[] dg2Raw = tlvPrefix.Concat(jpegNoEoi).ToArray();

        bool found = Dg2FaceImageExtractor.TryExtractImage(dg2Raw, out byte[] imageBytes, out string contentType);

        Assert.True(found);
        Assert.Equal("image/jpeg", contentType);
        Assert.Equal(jpegNoEoi, imageBytes);
    }

    [Fact]
    public void TryExtractImage_Jp2SignaturePresent_ExtractsFromSignatureToEnd()
    {
        byte[] tlvPrefix = { 0x75, 0x82, 0x01, 0x23 };
        byte[] jp2 = { 0x00, 0x00, 0x00, 0x0C, 0x6A, 0x50, 0x20, 0x20, 0x0D, 0x0A, 0x87, 0x0A, 0x01, 0x02, 0x03 };

        byte[] dg2Raw = tlvPrefix.Concat(jp2).ToArray();

        bool found = Dg2FaceImageExtractor.TryExtractImage(dg2Raw, out byte[] imageBytes, out string contentType);

        Assert.True(found);
        Assert.Equal("image/jp2", contentType);
        Assert.Equal(jp2, imageBytes);
    }

    [Fact]
    public void TryExtractImage_NoRecognizableImage_ReturnsFalse()
    {
        byte[] dg2Raw = { 0x75, 0x82, 0x01, 0x23, 0x00, 0x01, 0x02 };

        bool found = Dg2FaceImageExtractor.TryExtractImage(dg2Raw, out byte[] imageBytes, out string contentType);

        Assert.False(found);
        Assert.Empty(imageBytes);
        Assert.Empty(contentType);
    }
}

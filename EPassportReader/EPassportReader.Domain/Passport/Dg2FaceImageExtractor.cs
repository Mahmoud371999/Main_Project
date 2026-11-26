namespace EPassportReader.Domain.Passport;

/// <summary>
/// Extracts the embedded face image from a raw DG2 (Data Group 2) biometric
/// data block. DG2's raw bytes are ICAO 9303 / ISO 19794-5 TLV-wrapped (a
/// Biometric Information Template around a CBEFF facial record) - the image
/// itself (JPEG or JPEG2000) is embedded somewhere inside that structure,
/// not directly at the start of the buffer, so it cannot be handed to a
/// browser as-is.
///
/// Rather than fully parsing the ISO 19794-5 facial record header (exact
/// field offsets vary slightly by encoder), this locates the image by its
/// own file-format signature and takes everything from there onward - the
/// image data is always the final, and by far the largest, component of the
/// structure, which makes this reliable in practice without needing an
/// exact-offset parser.
/// </summary>
public static class Dg2FaceImageExtractor
{
    private static readonly byte[] JpegSoi = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] JpegEoi = { 0xFF, 0xD9 };
    private static readonly byte[] Jp2Signature = { 0x00, 0x00, 0x00, 0x0C, 0x6A, 0x50, 0x20, 0x20, 0x0D, 0x0A, 0x87, 0x0A };

    public static bool TryExtractImage(byte[] dg2Raw, out byte[] imageBytes, out string contentType)
    {
        int jpegStart = IndexOf(dg2Raw, JpegSoi);
        if (jpegStart >= 0)
        {
            int jpegEnd = LastIndexOf(dg2Raw, JpegEoi);
            int end = (jpegEnd >= 0 && jpegEnd > jpegStart) ? jpegEnd + JpegEoi.Length : dg2Raw.Length;

            imageBytes = dg2Raw[jpegStart..end];
            contentType = "image/jpeg";
            return true;
        }

        int jp2Start = IndexOf(dg2Raw, Jp2Signature);
        if (jp2Start >= 0)
        {
            imageBytes = dg2Raw[jp2Start..];
            contentType = "image/jp2";
            return true;
        }

        imageBytes = Array.Empty<byte>();
        contentType = string.Empty;
        return false;
    }

    private static int IndexOf(byte[] haystack, byte[] needle)
    {
        for (int i = 0; i <= haystack.Length - needle.Length; i++)
        {
            bool match = true;
            for (int j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j]) { match = false; break; }
            }
            if (match) return i;
        }
        return -1;
    }

    private static int LastIndexOf(byte[] haystack, byte[] needle)
    {
        for (int i = haystack.Length - needle.Length; i >= 0; i--)
        {
            bool match = true;
            for (int j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j]) { match = false; break; }
            }
            if (match) return i;
        }
        return -1;
    }
}

namespace EPassportReader.Infrastructure.Configuration;

public class SmartCardReaderOptions
{
    public const string SectionName = "SmartCardReader";

    /// <summary>Optional substring to match against available PC/SC reader names, for machines with more than one reader attached.</summary>
    public string? ReaderNameContains { get; set; }

    /// <summary>
    /// Delay, in milliseconds, between the MRZ scan completing and connecting
    /// to the contactless chip. Real hardware needs time for the operator to
    /// move the document from the MRZ/OCR scanner to the contactless pad;
    /// connecting too soon fails with RemovedCard.
    /// </summary>
    public int PassportPlacementDelayMs { get; set; } = 5000;
}

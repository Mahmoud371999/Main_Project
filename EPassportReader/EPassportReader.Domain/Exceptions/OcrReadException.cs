namespace EPassportReader.Domain.Exceptions;

/// <summary>The MRZ/OCR scan failed or produced unusable data.</summary>
public class OcrReadException : EPassportReaderException
{
    public override string ErrorCode => "OCR_FAILED";

    public OcrReadException(string message, Exception? innerException = null)
        : base(message, innerException) { }
    
}

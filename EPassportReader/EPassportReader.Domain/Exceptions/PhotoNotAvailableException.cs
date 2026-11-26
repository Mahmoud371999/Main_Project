namespace EPassportReader.Domain.Exceptions;

/// <summary>
/// No cached passport read exists yet, or its DG2 did not contain a
/// recognizable image.
/// </summary>
public class PhotoNotAvailableException : EPassportReaderException
{
    public override string ErrorCode => "PHOTO_NOT_AVAILABLE";

    public PhotoNotAvailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

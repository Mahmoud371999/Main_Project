namespace EPassportReader.Domain.Exceptions;

/// <summary>The reader is connected, but no chip responded (nothing was presented).</summary>
public class PassportNotDetectedException : EPassportReaderException
{
    public override string ErrorCode => "PASSPORT_NOT_DETECTED";

    public PassportNotDetectedException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

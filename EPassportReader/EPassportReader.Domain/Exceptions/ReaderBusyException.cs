namespace EPassportReader.Domain.Exceptions;

/// <summary>
/// A passport read is already in progress; the reader cannot start another
/// one concurrently.
/// </summary>
public class ReaderBusyException : EPassportReaderException
{
    public override string ErrorCode => "READER_BUSY";

    public ReaderBusyException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

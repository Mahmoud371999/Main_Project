namespace EPassportReader.Domain.Exceptions;

/// <summary>No PC/SC contactless reader could be found or connected to.</summary>
public class ReaderNotConnectedException : EPassportReaderException
{
    public override string ErrorCode => "READER_NOT_CONNECTED";

    public ReaderNotConnectedException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

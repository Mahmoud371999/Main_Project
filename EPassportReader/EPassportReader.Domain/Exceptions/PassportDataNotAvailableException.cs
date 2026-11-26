namespace EPassportReader.Domain.Exceptions;

/// <summary>No cached passport read exists yet to serve field data from.</summary>
public class PassportDataNotAvailableException : EPassportReaderException
{
    public override string ErrorCode => "PASSPORT_DATA_NOT_AVAILABLE";

    public PassportDataNotAvailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

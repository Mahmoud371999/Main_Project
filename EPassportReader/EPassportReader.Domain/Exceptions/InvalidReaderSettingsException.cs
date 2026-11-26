namespace EPassportReader.Domain.Exceptions;

/// <summary>The reader selection supplied by the caller refers to a device that is not available.</summary>
public class InvalidReaderSettingsException : EPassportReaderException
{
    public override string ErrorCode => "INVALID_READER_SETTINGS";

    public InvalidReaderSettingsException(string message, Exception? innerException = null)
        : base(message, innerException) { }
}

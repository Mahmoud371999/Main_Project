namespace EPassportReader.Domain.Exceptions;

/// <summary>The MRZ lines supplied by the caller (manual entry) are not a valid TD3 MRZ.</summary>
public class InvalidMrzException : EPassportReaderException
{
    public override string ErrorCode => "INVALID_MRZ";

    public InvalidMrzException(string message, Exception? innerException = null)
        : base(message, innerException) { }
}

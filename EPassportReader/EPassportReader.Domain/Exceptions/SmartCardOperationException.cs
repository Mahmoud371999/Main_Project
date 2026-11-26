namespace EPassportReader.Domain.Exceptions;

/// <summary>
/// A PACE authentication failure, or a failure in the internal (unexposed)
/// Chip Authentication / EF.SOD session setup. Deliberately shares one error
/// code across all of these: the API's public contract stops at DG1/DG2, so
/// callers must not be able to distinguish which internal step failed.
/// </summary>
public class SmartCardOperationException : EPassportReaderException
{
    public override string ErrorCode => "SMART_CARD_FAILED";

    public SmartCardOperationException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

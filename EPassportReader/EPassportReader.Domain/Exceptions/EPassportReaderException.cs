namespace EPassportReader.Domain.Exceptions;

/// <summary>
/// Base type for the small set of error conditions this implementation can
/// actually produce. Each subclass carries a stable, API-facing error code -
/// only codes that map to a real failure path in this codebase exist here.
/// </summary>
public abstract class EPassportReaderException : Exception
{
    public abstract string ErrorCode { get; }

    protected EPassportReaderException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

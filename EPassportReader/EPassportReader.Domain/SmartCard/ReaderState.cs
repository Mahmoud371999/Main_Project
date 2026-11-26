namespace EPassportReader.Domain.SmartCard;

public enum ReaderState
{
    Disconnected,
    Ready,
    Reading,
    Processing,
    Completed,
    Error
}

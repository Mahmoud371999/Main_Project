namespace EPassportReader.Domain.SmartCard;

/// <summary>
/// The reader devices the operator chose to use. A null value means "use the
/// configured default" (appsettings.json) for that reader.
/// </summary>
public sealed record ReaderSelection(string? ComPort, string? SmartCardReaderName)
{
    public static ReaderSelection None { get; } = new(null, null);
}

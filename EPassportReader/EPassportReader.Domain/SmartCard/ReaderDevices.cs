namespace EPassportReader.Domain.SmartCard;

/// <summary>The reader devices currently present on this machine, plus the configured defaults.</summary>
public sealed record ReaderDevices(
    IReadOnlyList<string> ComPorts,
    IReadOnlyList<string> SmartCardReaders,
    string? DefaultComPort,
    string? DefaultSmartCardReaderName);

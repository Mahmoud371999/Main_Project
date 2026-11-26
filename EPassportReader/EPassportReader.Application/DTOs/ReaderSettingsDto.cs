namespace EPassportReader.Application.DTOs;

public class ReaderSelectionDto
{
    public string? ComPort { get; init; }
    public string? SmartCardReaderName { get; init; }
}

/// <summary>Available devices, the operator's saved selection, and the appsettings defaults used where nothing is selected.</summary>
public class ReaderSettingsDto
{
    public required IReadOnlyList<string> ComPorts { get; init; }
    public required IReadOnlyList<string> SmartCardReaders { get; init; }
    public required ReaderSelectionDto Selected { get; init; }
    public required ReaderSelectionDto Defaults { get; init; }
}

/// <summary>Null or empty values clear the selection, so the configured default is used again.</summary>
public class UpdateReaderSettingsRequest
{
    public string? ComPort { get; init; }
    public string? SmartCardReaderName { get; init; }
}

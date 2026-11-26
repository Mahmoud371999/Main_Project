namespace EPassportReader.Application.DTOs;

/// <summary>The current PC/SC reader connection state, as reported by <see cref="EPassportReader.Application.Interfaces.IReaderStatusService"/>.</summary>
public class ReaderStatusDto
{
    public required string State { get; init; }
}

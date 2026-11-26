using EPassportReader.Domain.SmartCard;

namespace EPassportReader.Application.Interfaces;

/// <summary>Reports the current PC/SC reader connection state, independent of any in-progress read.</summary>
public interface IReaderStatusService
{
    Task<ReaderState> GetStatusAsync(CancellationToken cancellationToken);
}

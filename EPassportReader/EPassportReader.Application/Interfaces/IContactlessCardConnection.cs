using EPassportReader.Domain.SmartCard;

namespace EPassportReader.Application.Interfaces;

/// <summary>
/// Abstracts the PC/SC contactless connection to a single chip so the
/// smart-card session logic does not depend on the PCSC package directly.
/// </summary>
public interface IContactlessCardConnection : IDisposable
{
    ReaderState State { get; }

    Task ConnectAsync(CancellationToken cancellationToken);

    Task<byte[]> TransmitAsync(byte[] apdu, CancellationToken cancellationToken);

    void Disconnect();
}

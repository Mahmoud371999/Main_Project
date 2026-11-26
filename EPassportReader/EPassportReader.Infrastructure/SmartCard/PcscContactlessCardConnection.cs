using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.SmartCard;
using EPassportReader.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PCSC;

namespace EPassportReader.Infrastructure.SmartCard;

/// <summary>
/// Wraps the PC/SC connect/transmit/disconnect lifecycle that the existing
/// implementation performed inline in Program.cs. The APDU exchange semantics
/// (PCI selection, 258-byte receive buffer) are unchanged from the original
/// GeneralAuthenticate/General_AUTH_FullProcess SendApdu implementations.
/// </summary>
public sealed class PcscContactlessCardConnection : IContactlessCardConnection
{
    private readonly SmartCardReaderOptions _options;
    private readonly IReaderSettingsStore _settings;
    private readonly ILogger<PcscContactlessCardConnection> _logger;

    private ISCardContext? _context;
    private SCardReader? _reader;

    public PcscContactlessCardConnection(
        IOptions<SmartCardReaderOptions> options,
        IReaderSettingsStore settings,
        ILogger<PcscContactlessCardConnection> logger)
    {
        _options = options.Value;
        _settings = settings;
        _logger = logger;
    }

    public ReaderState State { get; private set; } = ReaderState.Disconnected;

    /// <summary>
    /// Exposes the connected PCSC reader to other Infrastructure-internal
    /// classes (the migrated PACE/CA/SM implementation, which is constructed
    /// directly against <see cref="SCardReader"/>). Intentionally not part of
    /// <see cref="IContactlessCardConnection"/> so the Application layer never
    /// sees a PCSC-specific type.
    /// </summary>
    internal SCardReader? Reader => _reader;

    public Task ConnectAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _context = ContextFactory.Instance.Establish(SCardScope.System);
        string[] readerNames = _context.GetReaders();

        if (readerNames.Length == 0)
        {
            State = ReaderState.Error;
            throw new ReaderNotConnectedException("No PC/SC contactless reader was found.");
        }

        string? selectedReader = _settings.Current.SmartCardReaderName;

        string readerName;
        if (!string.IsNullOrWhiteSpace(selectedReader))
        {
            readerName = Array.Find(readerNames, n => n.Equals(selectedReader, StringComparison.OrdinalIgnoreCase))
                ?? throw new ReaderNotConnectedException($"The selected contactless reader '{selectedReader}' is not connected.");
        }
        else
        {
            readerName = string.IsNullOrWhiteSpace(_options.ReaderNameContains)
                ? readerNames[0]
                : Array.Find(readerNames, n => n.Contains(_options.ReaderNameContains!, StringComparison.OrdinalIgnoreCase))
                  ?? readerNames[0];
        }

        _logger.LogInformation("Connecting to contactless reader {ReaderName}", readerName);

        _reader = new SCardReader(_context);
        SCardError rc = _reader.Connect(readerName, SCardShareMode.Shared, SCardProtocol.Any);

        if (rc != SCardError.Success)
        {
            State = ReaderState.Error;
            throw new ReaderNotConnectedException($"Failed to connect to contactless reader '{readerName}': {rc}");
        }

        State = ReaderState.Ready;
        return Task.CompletedTask;
    }

    public Task<byte[]> TransmitAsync(byte[] apdu, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_reader == null)
            throw new ReaderNotConnectedException("Not connected to a contactless reader.");

        byte[] recvBuffer = new byte[258];
        int recvLength = recvBuffer.Length;

        SCardError rc = _reader.Transmit(
            SCardPCI.GetPci(_reader.ActiveProtocol),
            apdu,
            apdu.Length,
            new SCardPCI(),
            recvBuffer,
            ref recvLength);

        if (rc != SCardError.Success)
            throw new SmartCardOperationException($"APDU transmit failed: {rc}");

        return Task.FromResult(recvBuffer[..recvLength]);
    }

    public void Disconnect()
    {
        if (_reader != null)
        {
            // Only ask PC/SC to disconnect if Connect() actually succeeded
            // (State == Ready). Otherwise the reader never received a card
            // handle, and calling Disconnect() on it throws an
            // InvalidOperationException that would replace - and hide - the
            // real ReaderNotConnectedException from the failed Connect().
            if (State == ReaderState.Ready)
                _reader.Disconnect(SCardReaderDisposition.Leave);

            _reader.Dispose();
            _reader = null;
        }

        _context?.Dispose();
        _context = null;

        State = ReaderState.Disconnected;
    }

    public void Dispose()
    {
        Disconnect();
    }
}

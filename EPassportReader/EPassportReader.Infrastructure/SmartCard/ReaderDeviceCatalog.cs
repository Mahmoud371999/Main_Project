using System.IO.Ports;
using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.SmartCard;
using EPassportReader.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PCSC;

namespace EPassportReader.Infrastructure.SmartCard;

public sealed class ReaderDeviceCatalog : IReaderDeviceCatalog
{
    private readonly MrzReaderOptions _mrzOptions;
    private readonly SmartCardReaderOptions _smartCardOptions;
    private readonly ILogger<ReaderDeviceCatalog> _logger;

    public ReaderDeviceCatalog(
        IOptions<MrzReaderOptions> mrzOptions,
        IOptions<SmartCardReaderOptions> smartCardOptions,
        ILogger<ReaderDeviceCatalog> logger)
    {
        _mrzOptions = mrzOptions.Value;
        _smartCardOptions = smartCardOptions.Value;
        _logger = logger;
    }

    public ReaderDevices GetDevices() => new(
        SortPorts(SerialPort.GetPortNames()),
        ReadPcscReaders(),
        _mrzOptions.PortName,
        _smartCardOptions.ReaderNameContains);

    /// <summary>Orders COM ports numerically (COM2 before COM10) and drops duplicates.</summary>
    public static IReadOnlyList<string> SortPorts(IEnumerable<string> ports) => ports
        .Where(p => !string.IsNullOrWhiteSpace(p))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(PortNumber)
        .ThenBy(p => p, StringComparer.OrdinalIgnoreCase)
        .ToList();

    private static int PortNumber(string port)
    {
        string digits = new(port.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out int number) ? number : int.MaxValue;
    }

    private IReadOnlyList<string> ReadPcscReaders()
    {
        try
        {
            using ISCardContext context = ContextFactory.Instance.Establish(SCardScope.System);
            return context.GetReaders().ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to list PC/SC readers");
            return Array.Empty<string>();
        }
    }
}

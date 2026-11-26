using EPassportReader.Application.DTOs;
using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.SmartCard;

namespace EPassportReader.Application.Services;

public sealed class ReaderSettingsService : IReaderSettingsService
{
    private readonly IReaderDeviceCatalog _catalog;
    private readonly IReaderSettingsStore _store;
    private readonly IReaderOperationGate _gate;

    public ReaderSettingsService(
        IReaderDeviceCatalog catalog,
        IReaderSettingsStore store,
        IReaderOperationGate gate)
    {
        _catalog = catalog;
        _store = store;
        _gate = gate;
    }

    public ReaderSettingsDto GetSettings() => WhileReaderIdle(() => Build(_catalog.GetDevices()));

    public ReaderSettingsDto Update(UpdateReaderSettingsRequest request) => WhileReaderIdle(() =>
    {
        ReaderDevices devices = _catalog.GetDevices();

        string? comPort = Resolve(request.ComPort, devices.ComPorts, "COM port");
        string? reader = Resolve(request.SmartCardReaderName, devices.SmartCardReaders, "contactless reader");

        _store.Update(new ReaderSelection(comPort, reader));

        return Build(devices);
    });

    // Listing or changing devices must not overlap a passport read, which owns
    // the serial port and the PC/SC connection. The read gate gives exactly
    // that exclusion.
    private T WhileReaderIdle<T>(Func<T> action)
    {
        if (!_gate.TryBeginRead())
            throw new ReaderBusyException("A passport read is in progress; reader settings are unavailable until it finishes.");

        try
        {
            return action();
        }
        finally
        {
            _gate.EndRead();
        }
    }

    private static string? Resolve(string? requested, IReadOnlyList<string> available, string label)
    {
        if (string.IsNullOrWhiteSpace(requested))
            return null;

        string wanted = requested.Trim();
        string? match = available.FirstOrDefault(a => string.Equals(a, wanted, StringComparison.OrdinalIgnoreCase));

        return match ?? throw new InvalidReaderSettingsException($"The {label} '{wanted}' was not found on this machine.");
    }

    private ReaderSettingsDto Build(ReaderDevices devices)
    {
        ReaderSelection selected = _store.Current;

        return new ReaderSettingsDto
        {
            ComPorts = devices.ComPorts,
            SmartCardReaders = devices.SmartCardReaders,
            Selected = new ReaderSelectionDto
            {
                ComPort = selected.ComPort,
                SmartCardReaderName = selected.SmartCardReaderName
            },
            Defaults = new ReaderSelectionDto
            {
                ComPort = devices.DefaultComPort,
                SmartCardReaderName = devices.DefaultSmartCardReaderName
            }
        };
    }
}

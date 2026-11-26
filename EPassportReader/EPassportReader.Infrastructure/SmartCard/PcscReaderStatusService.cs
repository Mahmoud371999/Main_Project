using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.SmartCard;
using Microsoft.Extensions.Logging;
using PCSC;

namespace EPassportReader.Infrastructure.SmartCard;

public sealed class PcscReaderStatusService : IReaderStatusService
{
    private readonly IReaderOperationGate _operationGate;
    private readonly ILogger<PcscReaderStatusService> _logger;

    public PcscReaderStatusService(IReaderOperationGate operationGate, ILogger<PcscReaderStatusService> logger)
    {
        _operationGate = operationGate;
        _logger = logger;
    }

    public Task<ReaderState> GetStatusAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A read is in progress - report that instead of probing PC/SC,
        // which avoids touching the reader context while the real
        // operation owns the physical connection.
        if (_operationGate.IsBusy)
            return Task.FromResult(ReaderState.Reading);

        try
        {
            using ISCardContext context = ContextFactory.Instance.Establish(SCardScope.System);
            string[] readers = context.GetReaders();

            return Task.FromResult(readers.Length > 0 ? ReaderState.Ready : ReaderState.Disconnected);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to query PC/SC reader status");
            return Task.FromResult(ReaderState.Error);
        }
    }
}

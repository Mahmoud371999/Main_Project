using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.Mrz;
using EPassportReader.Domain.Passport;
using Microsoft.Extensions.Logging;

namespace EPassportReader.Application.Services;

/// <summary>
/// Runs the current MVP flow end to end: MRZ scan -> smart-card session
/// setup (PACE/BAC plus whatever internal steps the chip requires) -> DG1 ->
/// DG2. Guarded by <see cref="IReaderOperationGate"/> so only one read runs
/// at a time, and caches the result in <see cref="ILastPassportReadCache"/>
/// so follow-up requests (photo, MRZ fields) can be served without
/// re-reading the chip.
/// </summary>
public class PassportReadService : IPassportReadService
{
    private readonly IMrzReader _mrzReader;
    private readonly ISmartCardSessionFactory _sessionFactory;
    private readonly IReaderOperationGate _operationGate;
    private readonly ILastPassportReadCache _lastReadCache;
    private readonly ILogger<PassportReadService> _logger;

    public PassportReadService(
        IMrzReader mrzReader,
        ISmartCardSessionFactory sessionFactory,
        IReaderOperationGate operationGate,
        ILastPassportReadCache lastReadCache,
        ILogger<PassportReadService> logger)
    {
        _mrzReader = mrzReader;
        _sessionFactory = sessionFactory;
        _operationGate = operationGate;
        _lastReadCache = lastReadCache;
        _logger = logger;
    }

    public async Task<PassportReadResult> ReadPassportAsync(CancellationToken cancellationToken)
    {
        if (!_operationGate.TryBeginRead())
            throw new ReaderBusyException("A passport read is already in progress.");

        try
        {
            _logger.LogInformation("Passport read started");

            MrzScanResult mrz = await _mrzReader.ReadMrzAsync(cancellationToken);

            using ISmartCardSession session = _sessionFactory.CreateSession();

            await session.ConnectAsync(cancellationToken);
            await session.EstablishSecureSessionAsync(mrz.KPiHex, cancellationToken);

            byte[] dataGroup1 = await session.ReadDataGroup1Async(cancellationToken);
            byte[] dataGroup2 = await session.ReadDataGroup2Async(cancellationToken);

            _logger.LogInformation("Passport read completed");

            var result = new PassportReadResult
            {
                MrzLine1 = mrz.Line1,
                MrzLine2 = mrz.Line2,
                DataGroup1 = dataGroup1,
                DataGroup2 = dataGroup2
            };

            _lastReadCache.Set(result);

            return result;
        }
        finally
        {
            _operationGate.EndRead();
        }
    }
}

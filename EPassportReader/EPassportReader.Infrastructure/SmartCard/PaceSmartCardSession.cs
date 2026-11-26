using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Ecc;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EPassportReader.Infrastructure.SmartCard;

/// <summary>
/// Orchestrates one passport read's smart-card session, scoped to a single
/// instance instead of shared static state. Migrated verbatim from the
/// original console app's sequence - only the coordination is new, the
/// underlying algorithms are untouched:
/// GeneralAuthenticate (EF.CardAccess) -> ECCurveFactory (curve detection) ->
/// General_AUTH_FullProcess (PACE) -> Decrypted_Nonce_S -> SM_APDU
/// (PACE-protected EF.COM/EF.SOD/DG14 read) -> D_PICC_CA_Graph (DG14 parsing)
/// -> Chip_Auth (Chip Authentication key agreement) -> CA_SecureMessaging
/// (internal EF.SOD read, required only to advance the SSC) -> Read_DG
/// (DG1/DG2). Chip Authentication and the internal EF.SOD read are required
/// by the existing implementation to reach a working DG1/DG2 read, but are
/// never exposed through ISmartCardSession - only DG1/DG2 bytes leave this
/// class.
/// </summary>
public sealed class PaceSmartCardSession : ISmartCardSession
{
    private readonly PcscContactlessCardConnection _connection;
    private readonly SmartCardReaderOptions _options;
    private readonly ILogger<PaceSmartCardSession> _logger;

    private Read_DG? _dataGroupReader;

    public PaceSmartCardSession(
        IOptions<SmartCardReaderOptions> options,
        IReaderSettingsStore settings,
        ILoggerFactory loggerFactory)
    {
        _options = options.Value;
        _connection = new PcscContactlessCardConnection(
            options,
            settings,
            loggerFactory.CreateLogger<PcscContactlessCardConnection>());
        _logger = loggerFactory.CreateLogger<PaceSmartCardSession>();
    }

    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        if (_options.PassportPlacementDelayMs > 0)
        {
            _logger.LogInformation(
                "Waiting {DelayMs}ms for the passport to be placed on the contactless reader",
                _options.PassportPlacementDelayMs);

            await Task.Delay(_options.PassportPlacementDelayMs, cancellationToken);
        }

        await _connection.ConnectAsync(cancellationToken);
    }

    public Task EstablishSecureSessionAsync(string kPiHex, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var reader = _connection.Reader
            ?? throw new ReaderNotConnectedException("Smart card session is not connected.");

        _logger.LogInformation("Starting initial card setup (EF.CardAccess read)");

        // Stage: initial card setup / EF.CardAccess read
        var tempParams = new BrainpoolP192r1Parameters();
        var setup = new GeneralAuthenticate(reader, tempParams);
        setup.Execute();

        if (string.IsNullOrEmpty(setup.EFCardAccessData))
            throw new PassportNotDetectedException("Failed to read EF.CardAccess from the chip.");

        // Stage: curve detection
        IECCurveParameters curveParams = ECCurveFactory.CreateFromEFCardAccess(setup.EFCardAccessData);
        string dTermHex = ECCurveFactory.GetDefaultDTermHex(curveParams);

        _logger.LogInformation("Starting PACE authentication using curve {CurveName}", curveParams.CurveName);

        // Stage: PACE authentication
        var pace = new General_AUTH_FullProcess(reader, curveParams, dTermHex);
        pace.SetEFCardAccessDataFromSetup(setup.EFCardAccessData);
        pace.Execute();

        if (string.IsNullOrEmpty(pace.Zhex) || string.IsNullOrEmpty(kPiHex))
            throw new SmartCardOperationException("PACE authentication failed (missing Z or Kπ).");

        var decNonce = new Decrypted_Nonce_S();
        decNonce.Execute(kPiHex, pace.Zhex);

        if (decNonce.DecryptedS == null)
            throw new SmartCardOperationException("Failed to decrypt PACE nonce s.");

        pace.ComputeAndSendQTerm(decNonce.DecryptedS, kPiHex);
        pace.SendAuthToken();

        if (pace.KSenc_bytes == null || pace.KSmac_bytes == null)
            throw new SmartCardOperationException("PACE session keys were not established.");

        _logger.LogInformation("PACE complete, reading EF.COM/EF.SOD/DG14 over the PACE-protected channel");

        // Stage: PACE-protected Secure Messaging read (EF.COM/EF.SOD/DG14 -
        // required to obtain the chip's Chip Authentication public key)
        var sm = new SM_APDU(reader, pace.KSenc_bytes, pace.KSmac_bytes);
        sm.RunDefaultSequence();

        // Stage: parse DG14, derive terminal CA key pair
        var caGraph = new D_PICC_CA_Graph();
        caGraph.ProcessDG14Data(sm.GetAllDecrypted());

        if (caGraph.ChipAuthPublicKey == null || caGraph.ChipAuthPrivateKey == null || caGraph.ExtractedCurveParams == null)
            // Message deliberately generic: this failure is internal to the
            // unexposed Chip Authentication session setup, not part of the
            // MVP's public contract.
            throw new SmartCardOperationException("Failed to establish a secure session with the chip.");

        _logger.LogInformation("Running internal Chip Authentication session setup");

        // Stage: Chip Authentication - internal session setup required by
        // the existing implementation before DG1/DG2 can be read; not
        // exposed through ISmartCardSession
        var chipAuth = new Chip_Auth();
        chipAuth.ProcessDG14AndRunCA(
            sm.GetAllDecrypted(),
            sm,
            caGraph.ChipAuthPublicKey,
            caGraph.ChipAuthPrivateKey.Value,
            caGraph.ExtractedCurveParams);

        if (chipAuth.KSenc_CA == null || chipAuth.KSmac_CA == null)
            // Message deliberately generic - see note above.
            throw new SmartCardOperationException("Failed to establish a secure session with the chip.");

        _logger.LogInformation("Running internal EF.SOD read to synchronize the Secure Messaging counter");

        // Stage: internal EF.SOD read - required only to advance the Secure
        // Messaging counter (SSC) to the value Read_DG expects (0x1E); the
        // SOD bytes themselves are not parsed, validated, or exposed
        var caSm = new CA_SecureMessaging(reader, chipAuth.KSenc_CA, chipAuth.KSmac_CA);
        caSm.SendSelectFile010E();
        caSm.ReadFileDataSequence();
        caSm.ReadEFSOD();

        // Ready to read DG1/DG2 over the CA-established channel
        _dataGroupReader = new Read_DG(reader, chipAuth.KSenc_CA, chipAuth.KSmac_CA);

        _logger.LogInformation("Secure session established, ready to read DG1/DG2");

        return Task.CompletedTask;
    }

    public Task<byte[]> ReadDataGroup1Async(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_dataGroupReader == null)
            throw new InvalidOperationException("Secure session has not been established.");

        _dataGroupReader.Read_DG1();

        return Task.FromResult(HexToBytes(_dataGroupReader.Dg1_hex ?? string.Empty));
    }

    public Task<byte[]> ReadDataGroup2Async(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_dataGroupReader == null)
            throw new InvalidOperationException("Secure session has not been established.");

        _dataGroupReader.Read_DG2();

        return Task.FromResult(HexToBytes(_dataGroupReader.Photo_hex ?? string.Empty));
    }

    private static byte[] HexToBytes(string hex)
    {
        byte[] result = new byte[hex.Length / 2];
        for (int i = 0; i < result.Length; i++)
            result[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return result;
    }

    public void Dispose()
    {
        _connection.Dispose();
    }
}

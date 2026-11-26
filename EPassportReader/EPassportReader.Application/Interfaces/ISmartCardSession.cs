namespace EPassportReader.Application.Interfaces;

/// <summary>
/// One passport-read's worth of smart-card interaction, scoped to a single
/// instance instead of shared static state. Deliberately keeps "session
/// setup" (PACE/BAC plus whatever additional internal steps the current
/// chip requires) separate from "data-group reading" so future phases
/// (DG14 processing, Passive Authentication, Terminal Authentication) can be
/// added as new methods/implementations without changing this contract or
/// the callers that only care about DG1/DG2.
/// </summary>
public interface ISmartCardSession : IDisposable
{
    Task ConnectAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Establishes PACE/BAC and any additional internal session setup the
    /// current chip requires, up to the point where DG1/DG2 can be read.
    /// </summary>
    /// <param name="kPiHex">The Kπ value derived from the MRZ (OCR) scan.</param>
    /// <param name="cancellationToken">Cancellation token for the operation.</param>
    Task EstablishSecureSessionAsync(string kPiHex, CancellationToken cancellationToken);

    Task<byte[]> ReadDataGroup1Async(CancellationToken cancellationToken);

    Task<byte[]> ReadDataGroup2Async(CancellationToken cancellationToken);
}

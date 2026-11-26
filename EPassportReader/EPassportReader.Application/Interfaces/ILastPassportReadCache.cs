using EPassportReader.Domain.Passport;

namespace EPassportReader.Application.Interfaces;

/// <summary>
/// Holds the single most recent successful passport read, in memory only,
/// so a separate follow-up request (e.g. to fetch just the photo) can
/// retrieve it without re-reading the chip. Not persisted - cleared by the
/// next successful read or an app restart. Deliberately a single slot, not
/// a keyed store: this system processes one passport read at a time
/// (enforced by IReaderOperationGate), so there is never more than one
/// "current" result to serve.
/// </summary>
public interface ILastPassportReadCache
{
    void Set(PassportReadResult result);

    PassportReadResult? Get();
}

namespace EPassportReader.Application.Interfaces;

/// <summary>
/// Tracks whether a passport read is currently in progress, across
/// concurrent HTTP requests. Must be registered as a singleton - a
/// per-request instance would provide no concurrency protection at all,
/// since every request otherwise gets its own scoped service instances.
/// </summary>
public interface IReaderOperationGate
{
    bool IsBusy { get; }

    bool TryBeginRead();

    void EndRead();
}

using EPassportReader.Application.Interfaces;

namespace EPassportReader.Application.Services;

/// <summary>
/// In-memory, thread-safe implementation backed by a binary semaphore. No
/// external dependencies (no PC/SC, no serial port), which is why this lives
/// in Application rather than Infrastructure.
/// </summary>
public sealed class ReaderOperationGate : IReaderOperationGate
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public bool IsBusy => _semaphore.CurrentCount == 0;

    public bool TryBeginRead() => _semaphore.Wait(0);

    public void EndRead() => _semaphore.Release();
}

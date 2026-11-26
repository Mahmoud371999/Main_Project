using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Passport;

namespace EPassportReader.Application.Services;

public sealed class LastPassportReadCache : ILastPassportReadCache
{
    private readonly object _lock = new();
    private PassportReadResult? _last;

    public void Set(PassportReadResult result)
    {
        lock (_lock)
        {
            _last = result;
        }
    }

    public PassportReadResult? Get()
    {
        lock (_lock)
        {
            return _last;
        }
    }
}

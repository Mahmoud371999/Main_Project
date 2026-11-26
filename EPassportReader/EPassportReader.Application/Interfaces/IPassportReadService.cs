using EPassportReader.Domain.Passport;

namespace EPassportReader.Application.Interfaces;

public interface IPassportReadService
{
    Task<PassportReadResult> ReadPassportAsync(CancellationToken cancellationToken);
}

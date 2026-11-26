using EPassportReader.Application.Interfaces;
using EPassportReader.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EPassportReader.Infrastructure.SmartCard;

public sealed class PaceSmartCardSessionFactory : ISmartCardSessionFactory
{
    private readonly IOptions<SmartCardReaderOptions> _options;
    private readonly IReaderSettingsStore _settings;
    private readonly ILoggerFactory _loggerFactory;

    public PaceSmartCardSessionFactory(
        IOptions<SmartCardReaderOptions> options,
        IReaderSettingsStore settings,
        ILoggerFactory loggerFactory)
    {
        _options = options;
        _settings = settings;
        _loggerFactory = loggerFactory;
    }

    public ISmartCardSession CreateSession()
        => new PaceSmartCardSession(_options, _settings, _loggerFactory);
}

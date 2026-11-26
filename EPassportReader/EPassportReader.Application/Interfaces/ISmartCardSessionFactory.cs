namespace EPassportReader.Application.Interfaces;

/// <summary>
/// Creates a new <see cref="ISmartCardSession"/> per read, so each passport
/// read gets its own connection and key state instead of sharing an instance
/// across requests.
/// </summary>
public interface ISmartCardSessionFactory
{
    ISmartCardSession CreateSession();
}

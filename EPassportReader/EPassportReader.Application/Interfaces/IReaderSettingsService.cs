using EPassportReader.Application.DTOs;

namespace EPassportReader.Application.Interfaces;

public interface IReaderSettingsService
{
    ReaderSettingsDto GetSettings();

    ReaderSettingsDto Update(UpdateReaderSettingsRequest request);
}

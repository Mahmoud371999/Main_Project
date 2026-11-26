using EPassportReader.Domain.SmartCard;

namespace EPassportReader.Application.Interfaces;

/// <summary>Lists the MRZ serial ports and PC/SC contactless readers present on this machine.</summary>
public interface IReaderDeviceCatalog
{
    ReaderDevices GetDevices();
}

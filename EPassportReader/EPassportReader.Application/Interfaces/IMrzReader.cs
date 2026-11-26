using EPassportReader.Domain.Mrz;

namespace EPassportReader.Application.Interfaces;

/// <summary>Abstracts the MRZ/OCR scan device so the read pipeline does not depend on a specific serial port implementation.</summary>
public interface IMrzReader
{
    Task<MrzScanResult> ReadMrzAsync(CancellationToken cancellationToken);
}

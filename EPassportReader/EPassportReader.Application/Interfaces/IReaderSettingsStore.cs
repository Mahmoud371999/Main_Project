using EPassportReader.Domain.SmartCard;

namespace EPassportReader.Application.Interfaces;

/// <summary>
/// Holds the operator's reader selection and keeps it across restarts. Must
/// be a singleton so every request sees the same selection.
/// </summary>
public interface IReaderSettingsStore
{
    ReaderSelection Current { get; }

    void Update(ReaderSelection selection);
}

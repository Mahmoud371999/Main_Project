using System.Text.Json;
using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.SmartCard;
using Microsoft.Extensions.Logging;

namespace EPassportReader.Infrastructure.Configuration;

/// <summary>
/// Keeps the operator's reader selection in a small JSON file under the
/// user's local application data, so it survives restarts and rebuilds.
/// </summary>
public sealed class JsonFileReaderSettingsStore : IReaderSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _filePath;
    private readonly ILogger<JsonFileReaderSettingsStore> _logger;
    private readonly object _lock = new();
    private ReaderSelection _current;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EPassportReader",
        "reader-settings.json");

    public JsonFileReaderSettingsStore(string filePath, ILogger<JsonFileReaderSettingsStore> logger)
    {
        _filePath = filePath;
        _logger = logger;
        _current = Load();
    }

    public ReaderSelection Current
    {
        get
        {
            lock (_lock)
                return _current;
        }
    }

    public void Update(ReaderSelection selection)
    {
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

            string tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(selection, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);

            _current = selection;
        }

        _logger.LogInformation(
            "Reader selection saved: COM port {ComPort}, contactless reader {Reader}",
            selection.ComPort ?? "(default)",
            selection.SmartCardReaderName ?? "(default)");
    }

    private ReaderSelection Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return ReaderSelection.None;

            var loaded = JsonSerializer.Deserialize<ReaderSelection>(File.ReadAllText(_filePath), JsonOptions);

            return loaded is null
                ? ReaderSelection.None
                : new ReaderSelection(Clean(loaded.ComPort), Clean(loaded.SmartCardReaderName));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read reader settings from {Path}; using the configured defaults", _filePath);
            return ReaderSelection.None;
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

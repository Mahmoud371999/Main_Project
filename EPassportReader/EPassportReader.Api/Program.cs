using EPassportReader.Api.Configuration;
using EPassportReader.Api.Middleware;
using EPassportReader.Application.Interfaces;
using EPassportReader.Application.Services;
using EPassportReader.Infrastructure.Configuration;
using EPassportReader.Infrastructure.Mrz;
using EPassportReader.Infrastructure.SmartCard;
using Microsoft.Extensions.Logging.Console;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "E-Passport Reader API",
        Version = "v1",
        Description = """
            Backend for DESKO passport reader hardware integration: MRZ/OCR scanning and
            contactless chip reading (MRZ -> PACE/BAC -> DG1 -> DG2).

            **Error codes** every endpoint may return in the `error.code` field:

            | Code | HTTP status | Meaning |
            |---|---|---|
            | `INVALID_MRZ` | 400 | The manually supplied MRZ lines are missing or not a valid TD3 MRZ |
            | `INVALID_READER_SETTINGS` | 400 | The selected COM port or contactless reader is not present on this machine |
            | `OCR_FAILED` | 422 | The MRZ scan failed or produced unusable data |
            | `READER_NOT_CONNECTED` | 503 | No contactless reader was found, or it could not be connected to |
            | `PASSPORT_NOT_DETECTED` | 404 | The reader is connected, but no chip responded (nothing was presented) |
            | `SMART_CARD_FAILED` | 500 | PACE or the internal chip-authentication session setup failed |
            | `READER_BUSY` | 409 | A passport read is already in progress |
            | `PHOTO_NOT_AVAILABLE` | 404 | No passport has been read yet, or its DG2 had no recognizable image |
            | `PASSPORT_DATA_NOT_AVAILABLE` | 404 | No passport has been read yet (MRZ field endpoints) |
            | `UNKNOWN_ERROR` | 500 | An unexpected, unclassified error |
            """
    });
});

// ValidateOnStart: a bad port name or baud rate fails when the app boots, not on the first read.
builder.Services.AddOptions<MrzReaderOptions>()
    .Bind(builder.Configuration.GetSection(MrzReaderOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.Configure<SmartCardReaderOptions>(builder.Configuration.GetSection(SmartCardReaderOptions.SectionName));

var corsSettings = builder.Configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();

const string CorsPolicyName = "ConfiguredOrigins";

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        if (corsSettings.AllowedOrigins.Length > 0)
        {
            policy.WithOrigins(corsSettings.AllowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });
});

if (!builder.Environment.IsDevelopment())
{
    // Console output is discarded in production (see below); keep ILogger output on stderr.
    builder.Services.Configure<ConsoleLoggerOptions>(options =>
    {
        options.LogToStandardErrorThreshold = LogLevel.Trace;
    });
}

// Singletons: shared across all requests.
builder.Services.AddSingleton<IReaderOperationGate, ReaderOperationGate>();
builder.Services.AddSingleton<ILastPassportReadCache, LastPassportReadCache>();
builder.Services.AddSingleton<IReaderSettingsStore>(sp => new JsonFileReaderSettingsStore(
    JsonFileReaderSettingsStore.DefaultPath,
    sp.GetRequiredService<ILogger<JsonFileReaderSettingsStore>>()));

builder.Services.AddScoped<IMrzReader, SerialPortMrzReader>();
builder.Services.AddScoped<ISmartCardSessionFactory, PaceSmartCardSessionFactory>();
builder.Services.AddScoped<IReaderStatusService, PcscReaderStatusService>();
builder.Services.AddScoped<IReaderDeviceCatalog, ReaderDeviceCatalog>();
builder.Services.AddScoped<IReaderSettingsService, ReaderSettingsService>();
builder.Services.AddScoped<IPassportReadService, PassportReadService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    // Silences the legacy Console.WriteLine diagnostics (MRZ, DG1/DG2, APDU, keys) in production.
    Console.SetOut(TextWriter.Null);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors(CorsPolicyName);

app.MapControllers();

app.Run();

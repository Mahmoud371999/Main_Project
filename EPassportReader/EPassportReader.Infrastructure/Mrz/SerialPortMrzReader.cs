using System.IO.Ports;
using System.Security.Cryptography;
using System.Text;
using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.Mrz;
using EPassportReader.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EPassportReader.Infrastructure.Mrz;

/// <summary>
/// Migrated from the original console app's OCR.cs. Opens the configured
/// serial port (COM8 by default - see MrzReaderOptions) per read instead of
/// keeping it open for the process lifetime, and supports cancellation
/// while waiting for a swipe. The MRZ parsing/Kpi-derivation logic itself is
/// unchanged from the original OCR.ProcessMRZ implementation.
/// </summary>
public sealed class SerialPortMrzReader : IMrzReader
{
    private readonly MrzReaderOptions _options;
    private readonly IReaderSettingsStore _settings;
    private readonly ILogger<SerialPortMrzReader> _logger;

    public SerialPortMrzReader(
        IOptions<MrzReaderOptions> options,
        IReaderSettingsStore settings,
        ILogger<SerialPortMrzReader> logger)
    {
        _options = options.Value;
        _settings = settings;
        _logger = logger;
    }

    public async Task<MrzScanResult> ReadMrzAsync(CancellationToken cancellationToken)
    {
        string portName = _settings.Current.ComPort ?? _options.PortName;

        Console.WriteLine(portName);

        using var port = new SerialPort(portName)
        {
            BaudRate = _options.BaudRate,
            Parity = Parity.None,
            DataBits = 8,
            StopBits = StopBits.One
        };

        var mrzBuffer = new StringBuilder();
        DateTime lastReceive = DateTime.Now;

        try
        {
            port.Open();
            _logger.LogInformation("Connected to MRZ reader on {PortName}", port.PortName);
            _logger.LogInformation("Waiting for a passport to be swiped");

            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (port.BytesToRead > 0)
                {
                    if ((DateTime.Now - lastReceive).TotalMilliseconds > 500)
                    {
                        mrzBuffer.Clear();
                    }

                    lastReceive = DateTime.Now;

                    byte[] buffer = new byte[port.BytesToRead];
                    port.Read(buffer, 0, buffer.Length);
                    string data = Encoding.ASCII.GetString(buffer);

                    mrzBuffer.Append(data);

                    string mrz = mrzBuffer.ToString();
                    string[] lines = mrz.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                    if ((lines.Length >= 2 && lines[0].Length >= 44) ||
                        (lines.Length >= 3 && lines[0].Length >= 30))
                    {
                        if (lines.Length >= 2)
                        {
                            _logger.LogInformation("MRZ first line captured (document info)");

                            // Hardware-debugging output, matching the original
                            // OCR.cs verbosity - intentionally kept for
                            // development. Fully silenced in production (see
                            // Program.cs); never routed through ILogger.
                            Console.WriteLine("\n═══════════════════════════════════════════════");
                            Console.WriteLine("First Line of MRZ (Document Info):");
                            Console.WriteLine(lines[0]);
                            Console.WriteLine("═══════════════════════════════════════════════\n");

                            return ProcessMrz(lines[0], lines[1]);
                        }
                    }
                }

                await Task.Delay(50, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new OcrReadException($"MRZ read failed: {ex.Message}", ex);
        }
        finally
        {
            if (port.IsOpen)
                port.Close();
        }
    }

    internal MrzScanResult ProcessMrz(string firstLine, string secondLine)
    {
        if (secondLine.Length < 28)
            throw new OcrReadException("MRZ second line is too short to derive the PACE password.");

        _logger.LogInformation("MRZ second line captured (used for key derivation)");

        // Hardware-debugging output, matching the original OCR.ProcessMRZ
        // verbosity - intentionally kept for development. Fully silenced in
        // production (see Program.cs); never routed through ILogger.
        Console.WriteLine("Second Line of MRZ (Used for Key Derivation):");
        Console.WriteLine(secondLine);
        Console.WriteLine();

        string part1 = secondLine.Substring(0, 10);
        string part2 = secondLine.Substring(13, 7);
        string part3 = secondLine.Substring(21, 7);

        Console.WriteLine("Extracted Data:");
        Console.WriteLine($"Part 1 (0-9):   {part1}");
        Console.WriteLine($"Part 2 (13-19): {part2}");
        Console.WriteLine($"Part 3 (21-27): {part3}");
        Console.WriteLine();

        string combined = part1 + part2 + part3;
        Console.WriteLine($"Combined: {combined}");

        string kSeedHex = ComputeSHA1(combined);
        Console.WriteLine($"K_value: {kSeedHex}");
        Console.WriteLine();

        byte[] kSeedBytes = HexStringToBytes(kSeedHex);
        byte[] suffix = new byte[] { 0x00, 0x00, 0x00, 0x03 };
        byte[] combinedBytes = kSeedBytes.Concat(suffix).ToArray();

        byte[] fullHash = ComputeSHA1Bytes(combinedBytes);
        byte[] kPiBytes = fullHash.Take(16).ToArray();
        string kPiHex = BytesToHexString(kPiBytes);

        Console.WriteLine($"Kπ_value (16 bytes): {kPiHex}");
        Console.WriteLine("\n---MRZ Processing Complete---\n");

        _logger.LogInformation("Derived Kπ for PACE key establishment");

        return new MrzScanResult
        {
            Line1 = firstLine,
            Line2 = secondLine,
            KSeedHex = kSeedHex,
            KPiHex = kPiHex
        };
    }

    private static string ComputeSHA1(string input)
    {
        using SHA1 sha1 = SHA1.Create();
        byte[] inputBytes = Encoding.UTF8.GetBytes(input);
        byte[] hashBytes = sha1.ComputeHash(inputBytes);
        return BytesToHexString(hashBytes);
    }

    private static byte[] ComputeSHA1Bytes(byte[] input)
    {
        using SHA1 sha1 = SHA1.Create();
        return sha1.ComputeHash(input);
    }

    private static byte[] HexStringToBytes(string hex)
    {
        int length = hex.Length;
        byte[] bytes = new byte[length / 2];

        for (int i = 0; i < length; i += 2)
        {
            bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
        }

        return bytes;
    }

    private static string BytesToHexString(byte[] bytes)
    {
        StringBuilder sb = new StringBuilder();
        foreach (byte b in bytes)
        {
            sb.Append(b.ToString("x2"));
        }
        return sb.ToString();
    }
}

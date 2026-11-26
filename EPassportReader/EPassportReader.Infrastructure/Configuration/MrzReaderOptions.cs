using System.ComponentModel.DataAnnotations;

namespace EPassportReader.Infrastructure.Configuration;

/// <summary>Serial-port settings for the MRZ/OCR scanner. Defaults match the hardware this was originally hardcoded against (COM8 @ 115200).</summary>
public class MrzReaderOptions
{
    public const string SectionName = "MrzReader";

    [Required(AllowEmptyStrings = false)]
    public string PortName { get; set; } = "COM8";

    [Range(110, 921600)]
    public int BaudRate { get; set; } = 115200;
}

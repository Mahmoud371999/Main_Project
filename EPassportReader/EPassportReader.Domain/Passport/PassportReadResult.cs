namespace EPassportReader.Domain.Passport;

/// <summary>
/// Result of the current MVP flow: OCR/MRZ -> PACE/BAC -> required internal
/// session setup -> DG1 -> DG2. Deliberately carries only what that flow
/// produces - no CA/SOD/session-key/SSC state, per the MVP scope boundary.
/// DG1/DG2 are the raw bytes decrypted off the chip (still TLV-wrapped, as
/// the existing implementation produces them); parsing them into individual
/// passport fields (name, DOB, document number, photo image) is a later,
/// separate concern (DTO/response-shaping phase), not introduced here.
/// </summary>
public class PassportReadResult
{
    public required string MrzLine1 { get; init; }
    public required string MrzLine2 { get; init; }
    public required byte[] DataGroup1 { get; init; }
    public required byte[] DataGroup2 { get; init; }
}

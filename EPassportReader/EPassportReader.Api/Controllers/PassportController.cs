using EPassportReader.Application.DTOs;
using EPassportReader.Application.Interfaces;
using EPassportReader.Domain.Exceptions;
using EPassportReader.Domain.Mrz;
using EPassportReader.Domain.Passport;
using Microsoft.AspNetCore.Mvc;

namespace EPassportReader.Api.Controllers;

[ApiController]
[Route("api/passport")]
[Produces("application/json")]
public class PassportController : ControllerBase
{
    private readonly IPassportReadService _passportReadService;
    private readonly ILastPassportReadCache _lastReadCache;

    public PassportController(IPassportReadService passportReadService, ILastPassportReadCache lastReadCache)
    {
        _passportReadService = passportReadService;
        _lastReadCache = lastReadCache;
    }


    [HttpPost("read")]
    public async Task<ActionResult<ApiResponse<PassportReadResponseDto>>> Read(CancellationToken cancellationToken)
    {
        var result = await _passportReadService.ReadPassportAsync(cancellationToken);

        return Ok(ApiResponse<PassportReadResponseDto>.Ok(result.ToDto()));
    }

    [HttpPost("read-manual")]
    public ActionResult<ApiResponse<PassportReadResponseDto>> ReadManual(string? MRZ1, string? MRZ2)
    {
        var (line1, line2) = ManualMrzValidator.Normalize(MRZ1, MRZ2);

        var result = new PassportReadResult()
        {
            MrzLine1 = line1,
            MrzLine2 = line2,
            DataGroup1 = new byte[0],
            DataGroup2 = new byte[0]
        };
        _lastReadCache.Set(result);
        return Ok(ApiResponse<PassportReadResponseDto>.Ok(result.ToDto()));
    }

  
    [HttpGet("photo")]
    [Produces("image/jpeg", "image/jp2", "application/json")]
    public IActionResult GetPhoto()
    {
        PassportReadResult? result = _lastReadCache.Get();
        if (result == null)
            throw new PhotoNotAvailableException("No passport has been read yet.");

        if (!Dg2FaceImageExtractor.TryExtractImage(result.DataGroup2, out byte[] imageBytes, out string contentType))
            throw new PhotoNotAvailableException("The last read passport does not contain a recognizable photo.");

        return File(imageBytes, contentType);
    }

   
    [HttpGet("firstname")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetFirstName() => GetMrzField(f => f.GivenNames);



    [HttpGet("surname")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetSurname() => GetMrzField(f => f.Surname);



    [HttpGet("dateofbirth")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetDateOfBirth() => GetMrzField(f => f.DateOfBirth);



    [HttpGet("sex")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetSex() => GetMrzField(f => f.Sex);


    [HttpGet("nationality")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetNationality() => GetMrzField(f => f.Nationality);


    [HttpGet("documentnumber")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetDocumentNumber() => GetMrzField(f => f.DocumentNumber);


    [HttpGet("documenttype")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetDocumentType() => GetMrzField(f => f.DocumentType);


    [HttpGet("validuntil")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetValidUntil() => GetMrzField(f => f.DateOfExpiry);


    [HttpGet("issuer")]
    public ActionResult<ApiResponse<MrzFieldValueDto>> GetIssuer() => GetMrzField(f => f.IssuingState);


    private ActionResult<ApiResponse<MrzFieldValueDto>> GetMrzField(Func<MrzTd3Fields, string> selector)
    {
        PassportReadResult? result = _lastReadCache.Get();
        if (result == null)
            throw new PassportDataNotAvailableException("No passport has been read yet.");

        MrzTd3Fields fields = MrzTd3Parser.Parse(result.MrzLine1, result.MrzLine2);

        return Ok(ApiResponse<MrzFieldValueDto>.Ok(new MrzFieldValueDto { Value = selector(fields) }));
    }
}

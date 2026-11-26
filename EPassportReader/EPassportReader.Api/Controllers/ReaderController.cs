using EPassportReader.Application.DTOs;
using EPassportReader.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EPassportReader.Api.Controllers;

[ApiController]
[Route("api/reader")]
[Produces("application/json")]
public class ReaderController : ControllerBase
{
    private readonly IReaderStatusService _statusService;
    private readonly IReaderSettingsService _settingsService;

    public ReaderController(IReaderStatusService statusService, IReaderSettingsService settingsService)
    {
        _statusService = statusService;
        _settingsService = settingsService;
    }

    [HttpGet("status")]
    [ProducesResponseType(typeof(ApiResponse<ReaderStatusDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ReaderStatusDto>>> GetStatus(CancellationToken cancellationToken)
    {
        var state = await _statusService.GetStatusAsync(cancellationToken);

        var dto = new ReaderStatusDto { State = state.ToString() };

        return Ok(ApiResponse<ReaderStatusDto>.Ok(dto));
    }

    [HttpGet("devices")]
    public ActionResult<ApiResponse<ReaderSettingsDto>> GetDevices()
        => Ok(ApiResponse<ReaderSettingsDto>.Ok(_settingsService.GetSettings()));

    [HttpPut("settings")]
    public ActionResult<ApiResponse<ReaderSettingsDto>> UpdateSettings([FromBody] UpdateReaderSettingsRequest request)
        => Ok(ApiResponse<ReaderSettingsDto>.Ok(_settingsService.Update(request)));
}

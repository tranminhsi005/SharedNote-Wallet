using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Reports;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ICurrentUserService _currentUser;

    public ReportsController(IReportService reportService, ICurrentUserService currentUser)
    {
        _reportService = reportService;
        _currentUser = currentUser;
    }

    [HttpGet("overview")]
    public async Task<ActionResult<ApiResponse<OverviewReportResponse>>> GetOverview(
        [FromQuery] OverviewReportQuery query,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
            return Unauthorized();

        var result = await _reportService.GetOverviewAsync(
            _currentUser.UserId.Value,
            query,
            cancellationToken);

        return Ok(ApiResponse<OverviewReportResponse>.Success(
            result,
            "Đã tải dữ liệu báo cáo."));
    }
}

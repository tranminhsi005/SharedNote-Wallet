using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/ai")]
public sealed class AiAgentController : ControllerBase
{
    private readonly IVoiceDraftService _voiceDraftService;

    public AiAgentController(IVoiceDraftService voiceDraftService)
    {
        _voiceDraftService = voiceDraftService;
    }

    [HttpPost("voice-draft")]
    public async Task<ActionResult<ApiResponse<VoiceDraftResponse>>> ParseVoiceDraft(
        VoiceDraftRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Transcript))
        {
            return BadRequest(new
            {
                message = "Vui lòng đọc hoặc nhập nội dung câu lệnh trước khi phân tích."
            });
        }

        var result = await _voiceDraftService.ParseAsync(request, cancellationToken);
        return Ok(ApiResponse<VoiceDraftResponse>.Success(
            result,
            "Đã phân tích giọng nói thành bản nháp."));
    }
}

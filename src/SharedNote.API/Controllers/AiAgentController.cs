using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SharedNote.Application.Common;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Domain.Enums;
using SharedNote.Infrastructure.Data;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/ai")]
public sealed class AiAgentController : ControllerBase
{
    private readonly IVoiceDraftService _voiceDraftService;
    private readonly IShAgentService _shAgentService;
    private readonly IShLiveSessionService _liveSessionService;
    private readonly AppDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<AiAgentController> _logger;

    public AiAgentController(
        IVoiceDraftService voiceDraftService,
        IShAgentService shAgentService,
        IShLiveSessionService liveSessionService,
        AppDbContext db,
        ICurrentUserService currentUser,
        ILogger<AiAgentController> logger)
    {
        _voiceDraftService = voiceDraftService;
        _shAgentService = shAgentService;
        _liveSessionService = liveSessionService;
        _db = db;
        _currentUser = currentUser;
        _logger = logger;
    }

    [HttpPost("chat")]
    public async Task<ActionResult<ApiResponse<ShAgentChatResponse>>> Chat(
        ShAgentChatRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new
            {
                message = "Vui lòng nhập hoặc nói nội dung cần SH hỗ trợ."
            });
        }

        if (request.Message.Length > 2000)
        {
            return BadRequest(new
            {
                message = "Nội dung tin nhắn quá dài (tối đa 2000 ký tự)."
            });
        }

        var result = await _shAgentService.ChatAsync(
            _currentUser.UserId.Value,
            request,
            cancellationToken);

        return Ok(ApiResponse<ShAgentChatResponse>.Success(
            result,
            "SH đã phản hồi."));
    }

    [HttpPost("live-ticket")]
    public ActionResult<ApiResponse<ShLiveTicketResponse>> CreateLiveTicket(
        [FromBody] ShLiveTicketRequest? request)
    {
        if (!_currentUser.UserId.HasValue)
            return Unauthorized();

        var result = _liveSessionService.IssueTicket(
            _currentUser.UserId.Value,
            request?.VoiceName);

        return Ok(ApiResponse<ShLiveTicketResponse>.Success(
            result,
            result.LiveAvailable
                ? "Đã cấp phiên đàm thoại trực tiếp."
                : "Chuyển sang chế độ đàm thoại giọng nói nội bộ."));
    }

    [AllowAnonymous]
    [HttpGet("live")]
    public async Task<IActionResult> ConnectLive(
        [FromQuery] string? ticket,
        CancellationToken cancellationToken)
    {
        if (!HttpContext.WebSockets.IsWebSocketRequest)
        {
            return BadRequest(new
            {
                message = "Endpoint này chỉ chấp nhận kết nối WebSocket."
            });
        }

        if (string.IsNullOrWhiteSpace(ticket) ||
            !_liveSessionService.TryConsumeTicket(ticket, out var payload))
        {
            return Unauthorized(new
            {
                message = "Phiên gọi không hợp lệ hoặc đã hết hạn."
            });
        }

        using var socket = await HttpContext.WebSockets.AcceptWebSocketAsync();
        await _liveSessionService.RunSessionAsync(
            socket,
            payload.UserId,
            payload.VoiceName,
            cancellationToken);

        return new EmptyResult();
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

        var hydratedRequest = await HydrateContextAsync(request, cancellationToken);
        var result = await _voiceDraftService.ParseAsync(hydratedRequest, cancellationToken);
        return Ok(ApiResponse<VoiceDraftResponse>.Success(
            result,
            "Đã phân tích giọng nói thành bản nháp."));
    }

    private async Task<VoiceDraftRequest> HydrateContextAsync(
        VoiceDraftRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
            return request;

        try
        {
            var userId = _currentUser.UserId.Value;

            var dbNotes = (await _db.Notes.AsNoTracking()
                .Where(x => x.DeletedAt == null &&
                    (x.OwnerId == userId || x.Shares.Any(s => s.UserId == userId)))
                .OrderByDescending(x => x.UpdatedAt)
                .Take(100)
                .Select(x => new { x.Id, x.Title, x.OwnerId })
                .ToListAsync(cancellationToken))
                .Select(x => new VoiceDraftTargetItem
                {
                    Id = x.Id,
                    Name = DisplayNoteTitle(x.Title),
                    CanManage = x.OwnerId == userId
                })
                .ToList();

            var dbTrashNotes = (await _db.Notes.AsNoTracking()
                .Where(x => x.DeletedAt != null && x.OwnerId == userId)
                .OrderByDescending(x => x.UpdatedAt)
                .Take(50)
                .Select(x => new { x.Id, x.Title })
                .ToListAsync(cancellationToken))
                .Select(x => new VoiceDraftTargetItem
                {
                    Id = x.Id,
                    Name = DisplayNoteTitle(x.Title),
                    CanManage = true
                })
                .ToList();

            var memberWalletIds = await _db.WalletMembers.AsNoTracking()
                .Where(m => m.UserId == userId && m.IsActive)
                .Select(m => new { m.WalletId, m.Role })
                .ToListAsync(cancellationToken);

            var accessibleWalletIdSet = memberWalletIds.Select(m => m.WalletId).ToHashSet();
            var ownerMemberWalletIdSet = memberWalletIds
                .Where(m => m.Role == WalletMemberRole.Owner)
                .Select(m => m.WalletId)
                .ToHashSet();

            var dbWallets = (await _db.Wallets.AsNoTracking()
                .Where(x => x.IsActive && (x.OwnerId == userId || accessibleWalletIdSet.Contains(x.Id)))
                .OrderByDescending(x => x.UpdatedAt)
                .Take(100)
                .Select(x => new { x.Id, x.Name, x.OwnerId })
                .ToListAsync(cancellationToken))
                .Select(x => new VoiceDraftTargetItem
                {
                    Id = x.Id,
                    Name = x.Name,
                    CanManage = x.OwnerId == userId || ownerMemberWalletIdSet.Contains(x.Id)
                })
                .ToList();

            var dbTodos = await _db.Todos.AsNoTracking()
                .Where(x => x.Note.DeletedAt == null &&
                    (x.Note.OwnerId == userId || x.Note.Shares.Any(s => s.UserId == userId)))
                .OrderBy(x => x.IsCompleted)
                .ThenBy(x => x.DueDate)
                .ThenByDescending(x => x.CreatedAt)
                .Take(120)
                .Select(x => new VoiceDraftTodoItem
                {
                    Id = x.Id,
                    NoteId = x.NoteId,
                    Title = x.Title
                })
                .ToListAsync(cancellationToken);

            var activeWalletIds = dbWallets.Select(w => w.Id).ToList();
            var dbTransactions = activeWalletIds.Count == 0
                ? []
                : (await _db.WalletTransactions.AsNoTracking()
                    .Where(x => activeWalletIds.Contains(x.WalletId))
                    .OrderByDescending(x => x.TransactionDate)
                    .ThenByDescending(x => x.CreatedAt)
                    .Take(80)
                    .Select(x => new { x.Id, x.WalletId, x.Description, x.Amount, x.Type, x.TransactionDate })
                    .ToListAsync(cancellationToken))
                    .Select(x => new VoiceDraftTransactionItem
                    {
                        Id = x.Id,
                        WalletId = x.WalletId,
                        Description = x.Description ?? string.Empty,
                        Amount = x.Amount,
                        Type = (int)x.Type,
                        TransactionDate = x.TransactionDate
                    })
                    .ToList();

            var accessibleNoteIds = dbNotes.Select(n => n.Id).ToList();
            var dbComments = accessibleNoteIds.Count == 0
                ? []
                : await _db.Comments.AsNoTracking()
                    .Where(c => c.DeletedAt == null && c.UserId == userId &&
                        accessibleNoteIds.Contains(c.NoteId))
                    .OrderByDescending(c => c.CreatedAt)
                    .Take(80)
                    .Select(c => new VoiceDraftCommentItem
                    {
                        Id = c.Id,
                        NoteId = c.NoteId,
                        Content = c.Content
                    })
                    .ToListAsync(cancellationToken);

            return new VoiceDraftRequest
            {
                Transcript = request.Transcript,
                CurrentPath = request.CurrentPath,
                ClientNowIso = request.ClientNowIso,
                Notes = dbNotes,
                TrashNotes = dbTrashNotes,
                Wallets = dbWallets,
                Todos = dbTodos,
                Transactions = dbTransactions,
                Comments = dbComments
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Failed to hydrate AI voice-draft context from database; falling back to client context.");
            return request;
        }
    }

    private static string DisplayNoteTitle(string? title) =>
        string.IsNullOrWhiteSpace(title) ? "Ghi chú không tiêu đề" : title;
}

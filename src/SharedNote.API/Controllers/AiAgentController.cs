using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    private readonly AppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public AiAgentController(
        IVoiceDraftService voiceDraftService,
        AppDbContext db,
        ICurrentUserService currentUser)
    {
        _voiceDraftService = voiceDraftService;
        _db = db;
        _currentUser = currentUser;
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

        var userId = _currentUser.UserId.Value;

        var dbNotes = await _db.Notes.AsNoTracking()
            .Where(x => x.DeletedAt == null &&
                (x.OwnerId == userId || x.Shares.Any(s => s.UserId == userId)))
            .OrderByDescending(x => x.UpdatedAt)
            .Take(100)
            .Select(x => new VoiceDraftTargetItem
            {
                Id = x.Id,
                Name = string.IsNullOrWhiteSpace(x.Title) ? "Ghi chú không tiêu đề" : x.Title,
                CanManage = x.OwnerId == userId
            })
            .ToListAsync(cancellationToken);

        var dbWallets = await _db.Wallets.AsNoTracking()
            .Where(x => x.IsActive &&
                (x.OwnerId == userId || _db.WalletMembers.Any(m => m.WalletId == x.Id && m.UserId == userId && m.IsActive)))
            .OrderByDescending(x => x.UpdatedAt)
            .Take(100)
            .Select(x => new VoiceDraftTargetItem
            {
                Id = x.Id,
                Name = x.Name,
                CanManage = x.OwnerId == userId || _db.WalletMembers.Any(m =>
                    m.WalletId == x.Id && m.UserId == userId && m.IsActive && m.Role == WalletMemberRole.Owner)
            })
            .ToListAsync(cancellationToken);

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

        var dbTransactions = await _db.WalletTransactions.AsNoTracking()
            .Where(x => _db.Wallets.Any(w => w.Id == x.WalletId && w.IsActive &&
                (w.OwnerId == userId || _db.WalletMembers.Any(m => m.WalletId == w.Id && m.UserId == userId && m.IsActive))))
            .OrderByDescending(x => x.TransactionDate)
            .ThenByDescending(x => x.CreatedAt)
            .Take(80)
            .Select(x => new VoiceDraftTransactionItem
            {
                Id = x.Id,
                WalletId = x.WalletId,
                Description = x.Description ?? string.Empty,
                Amount = x.Amount,
                Type = (int)x.Type,
                TransactionDate = x.TransactionDate
            })
            .ToListAsync(cancellationToken);

        return new VoiceDraftRequest
        {
            Transcript = request.Transcript,
            CurrentPath = request.CurrentPath,
            ClientNowIso = request.ClientNowIso,
            Notes = dbNotes.Count > 0 ? dbNotes : request.Notes,
            Wallets = dbWallets.Count > 0 ? dbWallets : request.Wallets,
            Todos = dbTodos.Count > 0 ? dbTodos : request.Todos,
            Transactions = dbTransactions.Count > 0 ? dbTransactions : request.Transactions
        };
    }
}

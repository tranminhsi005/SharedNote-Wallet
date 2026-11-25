using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedNote.Application.Interfaces;
using SharedNote.Infrastructure.Data;

namespace SharedNote.API.Controllers;

[ApiController]
[Authorize]
[Route("api/search")]
public sealed class SearchController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public SearchController(AppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? q, CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
            return Unauthorized();

        var userId = _currentUser.UserId.Value;
        var term = q?.Trim() ?? string.Empty;
        if (term.Length < 2)
            return Ok(new { notes = Array.Empty<object>(), todos = Array.Empty<object>(), wallets = Array.Empty<object>(), transactions = Array.Empty<object>(), notifications = Array.Empty<object>() });

        var notes = await _db.Notes.AsNoTracking()
            .Where(x => x.DeletedAt == null && (x.OwnerId == userId || x.Shares.Any(s => s.UserId == userId)) &&
                (x.Title.Contains(term) || x.Content.Contains(term)))
            .OrderByDescending(x => x.UpdatedAt).Take(10)
            .Select(x => new { x.Id, x.Title, x.UpdatedAt }).ToListAsync(cancellationToken);

        var todos = await _db.Todos.AsNoTracking()
            .Where(x => x.Note.DeletedAt == null && (x.Note.OwnerId == userId || x.Note.Shares.Any(s => s.UserId == userId)) &&
                (x.Title.Contains(term) || (x.Description != null && x.Description.Contains(term))))
            .OrderBy(x => x.DueDate).Take(10)
            .Select(x => new { x.Id, x.NoteId, x.Title, x.DueDate, x.IsCompleted }).ToListAsync(cancellationToken);

        var wallets = await _db.Wallets.AsNoTracking()
            .Where(x => x.IsActive && (x.OwnerId == userId || _db.WalletMembers.Any(m => m.WalletId == x.Id && m.UserId == userId && m.IsActive)) &&
                (x.Name.Contains(term) || (x.Description != null && x.Description.Contains(term))))
            .OrderBy(x => x.Name).Take(10)
            .Select(x => new { x.Id, x.Name, x.Currency, x.CurrentBalance }).ToListAsync(cancellationToken);

        var transactions = await _db.WalletTransactions.AsNoTracking()
            .Where(x => (x.Description != null && x.Description.Contains(term)) &&
                _db.Wallets.Any(w => w.Id == x.WalletId && w.IsActive &&
                    (w.OwnerId == userId || _db.WalletMembers.Any(m => m.WalletId == w.Id && m.UserId == userId && m.IsActive))))
            .OrderByDescending(x => x.TransactionDate).Take(10)
            .Select(x => new { x.Id, x.WalletId, x.Description, x.Amount, x.Type, x.TransactionDate })
            .ToListAsync(cancellationToken);

        var notifications = await _db.Notifications.AsNoTracking()
            .Where(x => x.UserId == userId && (x.Title.Contains(term) || x.Message.Contains(term)))
            .OrderByDescending(x => x.CreatedAt).Take(10)
            .Select(x => new { x.Id, x.Title, x.Message, x.NoteId, x.CreatedAt }).ToListAsync(cancellationToken);

        return Ok(new { notes, todos, wallets, transactions, notifications });
    }
}

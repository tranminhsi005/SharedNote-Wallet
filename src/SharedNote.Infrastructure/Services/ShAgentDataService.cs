using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SharedNote.Application.DTOs.Ai;
using SharedNote.Application.DTOs.Reports;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Domain.Enums;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Services;

/// <summary>Strictly user-scoped, read-only EF Core query & target-validation service for SH.</summary>
public sealed class ShAgentDataService : IShAgentDataService
{
    private readonly AppDbContext _db;
    private readonly IReportService _reportService;

    public ShAgentDataService(AppDbContext db, IReportService reportService)
    {
        _db = db;
        _reportService = reportService;
    }

    public async Task<object> GetPageSnapshotAsync(
        Guid currentUserId,
        ShAgentPageContext? pageContext,
        CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == currentUserId)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.FullName
            })
            .FirstOrDefaultAsync(cancellationToken);

        var unreadNotifications = await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == currentUserId && !n.IsRead, cancellationToken);

        var accessibleNotes = await _db.Notes.AsNoTracking()
            .Where(n => n.DeletedAt == null &&
                        (n.OwnerId == currentUserId || n.Shares.Any(s => s.UserId == currentUserId)))
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.UpdatedAt)
            .Take(40)
            .Select(n => new
            {
                n.Id,
                Title = string.IsNullOrWhiteSpace(n.Title) ? "Ghi chú không tiêu đề" : n.Title,
                n.IsPinned,
                n.ExpiresAt,
                CanManage = n.OwnerId == currentUserId,
                Permission = n.OwnerId == currentUserId
                    ? "Owner"
                    : n.Shares.Where(s => s.UserId == currentUserId)
                        .Select(s => s.Permission == NotePermission.Editor ? "Editor"
                            : s.Permission == NotePermission.Commenter ? "Commenter" : "Viewer")
                        .FirstOrDefault() ?? "Viewer"
            })
            .ToListAsync(cancellationToken);

        var trashNotes = await _db.Notes.AsNoTracking()
            .Where(n => n.DeletedAt != null && n.OwnerId == currentUserId)
            .OrderByDescending(n => n.DeletedAt)
            .Take(20)
            .Select(n => new
            {
                n.Id,
                Title = string.IsNullOrWhiteSpace(n.Title) ? "Ghi chú không tiêu đề" : n.Title,
                n.DeletedAt
            })
            .ToListAsync(cancellationToken);

        var accessibleWallets = await GetAccessibleWalletSummariesAsync(currentUserId, cancellationToken);

        object? activeEntity = null;
        bool? activeEntityAccessible = null;

        if (pageContext?.ActiveEntityId is Guid entityId && !string.IsNullOrWhiteSpace(pageContext.ActiveEntityType))
        {
            if (string.Equals(pageContext.ActiveEntityType, "note", StringComparison.OrdinalIgnoreCase))
            {
                activeEntity = await LoadActiveNoteSnapshotAsync(currentUserId, entityId, cancellationToken);
                activeEntityAccessible = activeEntity is not null;
            }
            else if (string.Equals(pageContext.ActiveEntityType, "wallet", StringComparison.OrdinalIgnoreCase))
            {
                activeEntity = await LoadActiveWalletSnapshotAsync(currentUserId, entityId, cancellationToken);
                activeEntityAccessible = activeEntity is not null;
            }
        }

        return new
        {
            currentUser = user,
            unreadNotificationCount = unreadNotifications,
            pageContext = new
            {
                currentPath = pageContext?.CurrentPath ?? "/",
                currentSearch = pageContext?.CurrentSearch,
                pageTitle = pageContext?.PageTitle,
                activeEntityType = pageContext?.ActiveEntityType,
                activeEntityId = pageContext?.ActiveEntityId,
                activeTab = pageContext?.ActiveTab,
                activeEntityAccessible
            },
            activeEntity,
            notesDirectory = accessibleNotes,
            trashNotesDirectory = trashNotes,
            walletsDirectory = accessibleWallets.Take(30).ToList()
        };
    }

    public async Task<VoiceDraftRequest> BuildScopedVoiceDraftContextAsync(
        Guid currentUserId,
        string transcript,
        ShAgentPageContext? pageContext,
        string? clientNowIso,
        CancellationToken cancellationToken = default)
    {
        var rawNotes = await _db.Notes.AsNoTracking()
            .Where(x => x.DeletedAt == null &&
                        (x.OwnerId == currentUserId || x.Shares.Any(s => s.UserId == currentUserId)))
            .OrderByDescending(x => x.UpdatedAt)
            .Take(100)
            .Select(x => new { x.Id, x.Title, x.OwnerId })
            .ToListAsync(cancellationToken);

        var notes = rawNotes
            .Select(x => new VoiceDraftTargetItem
            {
                Id = x.Id,
                Name = string.IsNullOrWhiteSpace(x.Title) ? "Ghi chú không tiêu đề" : x.Title,
                CanManage = x.OwnerId == currentUserId
            })
            .ToList();

        var rawTrash = await _db.Notes.AsNoTracking()
            .Where(x => x.DeletedAt != null && x.OwnerId == currentUserId)
            .OrderByDescending(x => x.UpdatedAt)
            .Take(50)
            .Select(x => new { x.Id, x.Title })
            .ToListAsync(cancellationToken);

        var trashNotes = rawTrash
            .Select(x => new VoiceDraftTargetItem
            {
                Id = x.Id,
                Name = string.IsNullOrWhiteSpace(x.Title) ? "Ghi chú không tiêu đề" : x.Title,
                CanManage = true
            })
            .ToList();

        var walletSummaries = await GetAccessibleWalletSummariesAsync(currentUserId, cancellationToken);
        var wallets = walletSummaries
            .Select(w => new VoiceDraftTargetItem
            {
                Id = w.Id,
                Name = w.Name,
                CanManage = w.CanManage
            })
            .ToList();

        var rawTodos = await _db.Todos.AsNoTracking()
            .Where(x => x.Note.DeletedAt == null &&
                        (x.Note.OwnerId == currentUserId || x.Note.Shares.Any(s => s.UserId == currentUserId)))
            .OrderBy(x => x.IsCompleted)
            .ThenBy(x => x.DueDate)
            .ThenByDescending(x => x.CreatedAt)
            .Take(120)
            .Select(x => new { x.Id, x.NoteId, x.Title })
            .ToListAsync(cancellationToken);

        var todos = rawTodos
            .Select(x => new VoiceDraftTodoItem
            {
                Id = x.Id,
                NoteId = x.NoteId,
                Title = x.Title
            })
            .ToList();

        var walletIds = wallets.Select(w => w.Id).ToList();
        var transactions = walletIds.Count == 0
            ? []
            : (await _db.WalletTransactions.AsNoTracking()
                .Where(x => walletIds.Contains(x.WalletId))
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

        return new VoiceDraftRequest
        {
            Transcript = transcript,
            CurrentPath = pageContext?.CurrentPath,
            ClientNowIso = clientNowIso,
            Notes = notes,
            TrashNotes = trashNotes,
            Wallets = wallets,
            Todos = todos,
            Transactions = transactions
        };
    }

    public async Task<object> ExecuteReadToolAsync(
        Guid currentUserId,
        string toolName,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken cancellationToken = default)
    {
        return toolName switch
        {
            "get_my_profile" => await GetMyProfileAsync(currentUserId, cancellationToken),
            "list_notes" => await ListNotesAsync(currentUserId, args, cancellationToken),
            "get_note_detail" => await GetNoteDetailAsync(currentUserId, args, pageContext, cancellationToken),
            "list_trash_notes" => await ListTrashNotesAsync(currentUserId, args, cancellationToken),
            "list_note_shares" => await ListNoteSharesAsync(currentUserId, args, pageContext, cancellationToken),
            "list_todos" => await ListTodosAsync(currentUserId, args, pageContext, cancellationToken),
            "list_note_comments" => await ListNoteCommentsAsync(currentUserId, args, pageContext, cancellationToken),
            "list_notifications" => await ListNotificationsAsync(currentUserId, args, cancellationToken),
            "list_wallets" => await ListWalletsAsync(currentUserId, args, cancellationToken),
            "list_wallet_transactions" => await ListWalletTransactionsAsync(currentUserId, args, pageContext, cancellationToken),
            "get_wallet_statistics" => await GetWalletStatisticsAsync(currentUserId, args, pageContext, cancellationToken),
            "get_overview_report" => await GetOverviewReportAsync(currentUserId, args, pageContext, cancellationToken),
            "list_wallet_transfers" => await ListWalletTransfersAsync(currentUserId, args, pageContext, cancellationToken),
            "list_wallet_members" => await ListWalletMembersAsync(currentUserId, args, pageContext, cancellationToken),
            "list_wallet_audit_logs" => await ListWalletAuditLogsAsync(currentUserId, args, pageContext, cancellationToken),
            "global_search" => await GlobalSearchAsync(currentUserId, args, cancellationToken),
            _ => new { error = $"Công cụ truy vấn '{toolName}' không được hỗ trợ." }
        };
    }

    public async Task<ShAgentTargetValidationResult> ValidateOwnedOrAccessibleTargetAsync(
        Guid currentUserId,
        string intent,
        VoiceDraftPayload draft,
        ShAgentPageContext? pageContext,
        CancellationToken cancellationToken = default)
    {
        switch (intent)
        {
            case "create_note":
            case "create_wallet":
            case "update_profile":
                return new ShAgentTargetValidationResult { IsValid = true };

            case "navigate":
            {
                if (draft.TargetId is Guid navId)
                {
                    if (string.Equals(draft.TargetType, "wallet", StringComparison.OrdinalIgnoreCase))
                    {
                        var wallet = await FindAccessibleWalletAsync(currentUserId, navId, null, cancellationToken);
                        if (wallet is null)
                            return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Bạn không có quyền truy cập ví này hoặc ví không tồn tại." };
                        return new ShAgentTargetValidationResult { IsValid = true, TargetLabel = wallet.Name };
                    }
                    if (string.Equals(draft.TargetType, "note", StringComparison.OrdinalIgnoreCase))
                    {
                        var note = await FindAccessibleNoteAsync(currentUserId, navId, null, includeTrash: false, cancellationToken);
                        if (note is null)
                            return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Bạn không có quyền truy cập ghi chú này hoặc ghi chú không tồn tại." };
                        return new ShAgentTargetValidationResult { IsValid = true, TargetLabel = note.Title };
                    }
                }
                return new ShAgentTargetValidationResult { IsValid = true };
            }

            case "restore_note":
            {
                var trash = await FindAccessibleNoteAsync(currentUserId, draft.TargetId, draft.TargetName ?? draft.SearchQuery, includeTrash: true, cancellationToken);
                if (trash is null)
                    return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Không tìm thấy ghi chú phù hợp trong thùng rác của bạn." };
                if (trash.OwnerId != currentUserId)
                    return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Bạn chỉ có thể khôi phục ghi chú do chính bạn sở hữu." };
                draft.TargetType = "note";
                draft.TargetId = trash.Id;
                draft.TargetName = trash.Title;
                return new ShAgentTargetValidationResult { IsValid = true, TargetLabel = trash.Title };
            }

            case "open_note":
            case "pin_note":
            case "update_note":
            case "share_note":
            case "add_comment":
            case "update_comment":
            case "create_todo":
            case "update_todo":
            case "open_todo":
            case "toggle_todo":
            {
                var fallbackId = draft.TargetId ?? (pageContext?.ActiveEntityType == "note" ? pageContext.ActiveEntityId : null);
                var note = await FindAccessibleNoteAsync(currentUserId, fallbackId, draft.TargetName ?? draft.SearchQuery, includeTrash: false, cancellationToken);

                if (intent == "create_todo" && note is null && !draft.TargetId.HasValue && string.IsNullOrWhiteSpace(draft.TargetName))
                {
                    return new ShAgentTargetValidationResult { IsValid = true };
                }

                if (intent == "open_todo" && note is null && draft.TodoId is Guid todoLookupId)
                {
                    var todoMatch = await _db.Todos.AsNoTracking()
                        .Where(t => t.Id == todoLookupId && t.Note.DeletedAt == null &&
                                    (t.Note.OwnerId == currentUserId || t.Note.Shares.Any(s => s.UserId == currentUserId)))
                        .Select(t => new { t.Id, t.NoteId, t.Title, NoteTitle = t.Note.Title })
                        .FirstOrDefaultAsync(cancellationToken);
                    if (todoMatch is not null)
                    {
                        draft.TargetType = "note";
                        draft.TargetId = todoMatch.NoteId;
                        draft.TargetName = todoMatch.NoteTitle;
                        return new ShAgentTargetValidationResult { IsValid = true, TargetLabel = todoMatch.Title };
                    }
                }

                if (intent == "open_todo" && note is null)
                {
                    return new ShAgentTargetValidationResult { IsValid = true };
                }

                if (note is null)
                {
                    var accessibleNotes = await _db.Notes.AsNoTracking()
                        .Where(n => n.DeletedAt == null &&
                                    (n.OwnerId == currentUserId || n.Shares.Any(s => s.UserId == currentUserId)))
                        .OrderByDescending(n => n.IsPinned)
                        .ThenByDescending(n => n.UpdatedAt)
                        .Take(8)
                        .Select(n => new
                        {
                            n.Id,
                            Title = string.IsNullOrWhiteSpace(n.Title) ? "Ghi chú không tiêu đề" : n.Title
                        })
                        .ToListAsync(cancellationToken);

                    if (accessibleNotes.Count == 0)
                    {
                        return new ShAgentTargetValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = "Bạn chưa có ghi chú nào để thực hiện thao tác này. Bạn có muốn mình mở trang tạo ghi chú mới không?"
                        };
                    }

                    var choices = accessibleNotes
                        .Select(n => new ShAgentChoiceOption
                        {
                            Id = n.Id.ToString(),
                            Label = n.Title
                        })
                        .ToList();

                    var noteHint = draft.TargetName ?? draft.SearchQuery;
                    var msg = string.IsNullOrWhiteSpace(noteHint)
                        ? "Bạn muốn chọn ghi chú nào cho thao tác này?"
                        : $"Mình không tìm thấy ghi chú \"{noteHint}\" trong tài khoản của bạn. Bạn muốn chọn ghi chú nào trong các ghi chú hiện có?";

                    return new ShAgentTargetValidationResult
                    {
                        IsValid = false,
                        NeedsSelection = true,
                        MissingTargetKind = "note",
                        AvailableChoices = choices,
                        ErrorMessage = msg
                    };
                }

                if (intent == "share_note" && !note.CanManage)
                {
                    return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Chỉ chủ sở hữu ghi chú mới có quyền chia sẻ ghi chú này." };
                }

                if (intent is "update_note" or "create_todo" or "update_todo" or "toggle_todo" && !note.CanEdit)
                {
                    return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Bạn chỉ có quyền xem hoặc bình luận trên ghi chú này, không thể chỉnh sửa." };
                }

                if (intent == "add_comment" && !note.CanComment)
                {
                    return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Bạn chỉ có quyền xem trên ghi chú này, không có quyền bình luận." };
                }

                if (intent is "update_todo" or "toggle_todo" && draft.TodoId is Guid todoId)
                {
                    var ownsTodo = await _db.Todos.AsNoTracking()
                        .AnyAsync(t => t.Id == todoId && t.NoteId == note.Id, cancellationToken);
                    if (!ownsTodo)
                        return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Công việc được chọn không thuộc ghi chú này." };
                }

                if (intent == "update_comment" && draft.CommentId is Guid commentId)
                {
                    var canEditComment = await _db.Comments.AsNoTracking()
                        .AnyAsync(c => c.Id == commentId && c.NoteId == note.Id && c.UserId == currentUserId && c.DeletedAt == null, cancellationToken);
                    if (!canEditComment)
                        return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Bạn chỉ có thể sửa bình luận của chính mình trong ghi chú này." };
                }

                draft.TargetType = "note";
                draft.TargetId = note.Id;
                draft.TargetName = note.Title;
                return new ShAgentTargetValidationResult { IsValid = true, TargetLabel = note.Title };
            }

            case "open_wallet":
            case "update_wallet":
            case "share_wallet":
            case "create_transaction":
            case "update_transaction":
            case "find_transaction":
            case "create_transfer":
            case "view_wallet_report":
            {
                if (intent == "view_wallet_report")
                {
                    var reportDomain = draft.ReportDomain?.Trim().ToLowerInvariant();
                    if (reportDomain is "notes" or "todos" &&
                        !draft.TargetId.HasValue &&
                        string.IsNullOrWhiteSpace(draft.TargetName))
                    {
                        draft.TargetType = null;
                        return new ShAgentTargetValidationResult
                        {
                            IsValid = true,
                            TargetLabel = reportDomain == "notes" ? "Báo cáo Ghi chú" : "Báo cáo Công việc"
                        };
                    }
                }

                var fallbackWalletId = intent == "create_transfer"
                    ? (draft.FromWalletId ?? draft.TargetId ?? (pageContext?.ActiveEntityType == "wallet" ? pageContext.ActiveEntityId : null))
                    : (draft.TargetId ?? (pageContext?.ActiveEntityType == "wallet" ? pageContext.ActiveEntityId : null));

                var walletNameHint = intent == "create_transfer"
                    ? (draft.FromWalletName ?? draft.TargetName)
                    : (draft.TargetName ?? draft.SearchQuery);

                var wallet = await FindAccessibleWalletAsync(currentUserId, fallbackWalletId, walletNameHint, cancellationToken);
                if (intent == "view_wallet_report" && wallet is null && !fallbackWalletId.HasValue && string.IsNullOrWhiteSpace(walletNameHint))
                {
                    var domainLabel = draft.ReportDomain?.Trim().ToLowerInvariant() switch
                    {
                        "notes" => "Báo cáo Ghi chú",
                        "todos" => "Báo cáo Công việc",
                        "wallets" => "Báo cáo Ví",
                        "transactions" => "Báo cáo Giao dịch",
                        _ => "Báo cáo tổng quan"
                    };
                    return new ShAgentTargetValidationResult { IsValid = true, TargetLabel = domainLabel };
                }

                if (wallet is null)
                {
                    var allWallets = await GetAccessibleWalletSummariesAsync(currentUserId, cancellationToken);
                    var eligible = intent is "share_wallet" or "update_wallet"
                        ? allWallets.Where(w => w.Role == WalletMemberRole.Owner).ToList()
                        : intent is "create_transaction" or "update_transaction" or "create_transfer"
                            ? allWallets.Where(w => w.Role != WalletMemberRole.Viewer).ToList()
                            : allWallets;

                    if (eligible.Count == 0)
                    {
                        return new ShAgentTargetValidationResult
                        {
                            IsValid = false,
                            ErrorMessage = allWallets.Count == 0
                                ? "Bạn chưa có ví nào để thực hiện thao tác này. Bạn có muốn mình mở trang tạo ví mới không?"
                                : "Bạn không có ví nào có đủ quyền để thực hiện thao tác này."
                        };
                    }

                    var choices = eligible
                        .Take(8)
                        .Select(w => new ShAgentChoiceOption
                        {
                            Id = w.Id.ToString(),
                            Label = w.Name
                        })
                        .ToList();

                    var promptMsg = string.IsNullOrWhiteSpace(walletNameHint)
                        ? (intent == "create_transaction"
                            ? "Bạn muốn chọn ví nào cho giao dịch này?"
                            : intent == "create_transfer"
                                ? "Bạn muốn chuyển tiền từ ví nào?"
                                : "Bạn muốn chọn ví nào cho thao tác này?")
                        : $"Mình không tìm thấy ví \"{walletNameHint}\" trong tài khoản của bạn. Bạn muốn chọn ví nào trong các ví hiện có?";

                    return new ShAgentTargetValidationResult
                    {
                        IsValid = false,
                        NeedsSelection = true,
                        MissingTargetKind = "wallet",
                        AvailableChoices = choices,
                        ErrorMessage = promptMsg
                    };
                }

                if (intent is "share_wallet" or "update_wallet" && wallet.Role != WalletMemberRole.Owner)
                {
                    return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Chỉ chủ sở hữu (Owner) mới có quyền sửa cấu hình hoặc quản lý thành viên ví." };
                }

                if (intent is "create_transaction" or "update_transaction" or "create_transfer" && wallet.Role == WalletMemberRole.Viewer)
                {
                    return new ShAgentTargetValidationResult { IsValid = false, ErrorMessage = "Bạn đang là Viewer của ví này nên không có quyền tạo/sửa giao dịch hoặc chuyển tiền." };
                }

                if (intent == "create_transfer" && (draft.ToWalletId.HasValue || !string.IsNullOrWhiteSpace(draft.ToWalletName)))
                {
                    var destWallet = await FindAccessibleWalletAsync(currentUserId, draft.ToWalletId, draft.ToWalletName, cancellationToken);
                    if (destWallet is null)
                    {
                        draft.ToWalletId = null;
                    }
                    else
                    {
                        draft.ToWalletId = destWallet.Id;
                        draft.ToWalletName = destWallet.Name;
                    }
                }

                if (intent == "update_transaction" && draft.TransactionId is Guid txId)
                {
                    var txExists = await _db.WalletTransactions.AsNoTracking()
                        .AnyAsync(t => t.Id == txId && t.WalletId == wallet.Id, cancellationToken);
                    if (!txExists)
                        draft.TransactionId = null;
                }

                draft.TargetType = "wallet";
                draft.TargetId = wallet.Id;
                draft.TargetName = wallet.Name;
                if (intent == "create_transfer")
                {
                    draft.FromWalletId = wallet.Id;
                    draft.FromWalletName = wallet.Name;
                }

                return new ShAgentTargetValidationResult { IsValid = true, TargetLabel = wallet.Name };
            }

            default:
                return new ShAgentTargetValidationResult { IsValid = true };
        }
    }

    public async Task<ShAgentTodoCompletionResult> SetTodosCompletionAsync(
        Guid currentUserId,
        IReadOnlyList<Guid>? todoIds,
        IReadOnlyList<string>? todoTitles,
        Guid? noteIdHint,
        bool isCompleted,
        ShAgentPageContext? pageContext,
        CancellationToken cancellationToken = default)
    {
        var preferredNoteId = noteIdHint
            ?? (string.Equals(pageContext?.ActiveEntityType, "note", StringComparison.OrdinalIgnoreCase)
                ? pageContext?.ActiveEntityId
                : null);

        var accessibleTodos = await _db.Todos
            .Include(t => t.Note)
                .ThenInclude(n => n.Shares)
            .Where(t => t.Note.DeletedAt == null &&
                        (t.Note.OwnerId == currentUserId || t.Note.Shares.Any(s => s.UserId == currentUserId)))
            .OrderByDescending(t => t.UpdatedAt)
            .ToListAsync(cancellationToken);

        var matchedById = new Dictionary<Guid, SharedNote.Domain.Entities.Todo>();
        var notFound = new List<string>();

        if (todoIds is { Count: > 0 })
        {
            foreach (var id in todoIds.Where(x => x != Guid.Empty).Distinct())
            {
                var hit = accessibleTodos.FirstOrDefault(t => t.Id == id);
                if (hit is not null)
                    matchedById[hit.Id] = hit;
                else
                    notFound.Add(id.ToString());
            }
        }

        if (todoTitles is { Count: > 0 })
        {
            foreach (var rawQuery in todoTitles)
            {
                var cleaned = CleanTodoLookupPhrase(rawQuery);
                if (string.IsNullOrWhiteSpace(cleaned))
                    continue;

                var normQuery = FoldVietnamese(cleaned);
                if (string.IsNullOrWhiteSpace(normQuery))
                    continue;

                var pool = preferredNoteId.HasValue
                    ? accessibleTodos.OrderByDescending(t => t.NoteId == preferredNoteId.Value).ToList()
                    : accessibleTodos;

                var exact = pool.FirstOrDefault(t => string.Equals(FoldVietnamese(t.Title), normQuery, StringComparison.Ordinal));
                var partial = exact ?? pool.FirstOrDefault(t =>
                {
                    var normTitle = FoldVietnamese(t.Title);
                    return normTitle.Contains(normQuery, StringComparison.Ordinal) ||
                           (normTitle.Length >= 3 && normQuery.Contains(normTitle, StringComparison.Ordinal));
                });

                if (partial is not null)
                    matchedById[partial.Id] = partial;
                else
                    notFound.Add(cleaned);
            }
        }

        var updated = new List<ShAgentTodoCompletionItem>();
        var skippedReadOnly = new List<string>();
        var changed = false;

        foreach (var todo in matchedById.Values)
        {
            var canEdit = todo.Note.OwnerId == currentUserId ||
                          todo.Note.Shares.Any(s => s.UserId == currentUserId && s.Permission == NotePermission.Editor);

            if (!canEdit)
            {
                skippedReadOnly.Add(todo.Title);
                continue;
            }

            if (isCompleted)
            {
                if (!todo.IsCompleted)
                {
                    todo.Complete();
                    changed = true;
                }
            }
            else
            {
                if (todo.IsCompleted)
                {
                    todo.Uncomplete();
                    changed = true;
                }
            }

            updated.Add(new ShAgentTodoCompletionItem
            {
                Id = todo.Id,
                NoteId = todo.NoteId,
                NoteTitle = string.IsNullOrWhiteSpace(todo.Note.Title) ? "Ghi chú không tiêu đề" : todo.Note.Title,
                Title = todo.Title,
                IsCompleted = todo.IsCompleted
            });
        }

        if (changed)
            await _db.SaveChangesAsync(cancellationToken);

        return new ShAgentTodoCompletionResult
        {
            IsCompleted = isCompleted,
            UpdatedTodos = updated,
            ReadOnlySkippedTitles = skippedReadOnly,
            NotFoundQueries = notFound
        };
    }

    private static string CleanTodoLookupPhrase(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var s = raw.Trim().Trim(',', '.', ';', ':', '"', '\'');
        s = Regex.Replace(s, @"^(?:đánh\s*dấu|tích(?:\s*chọn)?|hoàn\s*thành|bỏ\s*(?:đánh\s*dấu|hoàn\s*thành)|làm\s*xong)\s+", string.Empty, RegexOptions.IgnoreCase).Trim();
        s = Regex.Replace(s, @"^(?:công\s*việc|việc(?:\s*cần\s*làm)?|nhiệm\s*vụ|todo|ghi\s*chú|khi\s*chú|note)\s+", string.Empty, RegexOptions.IgnoreCase).Trim();
        s = Regex.Replace(s, @"\s+(?:đã\s*)?(?:hoàn\s*thành|xong(?:\s*rồi)?|chưa\s*(?:xong|hoàn\s*thành))$", string.Empty, RegexOptions.IgnoreCase).Trim();
        return s.Trim(',', '.', ';', ':', '"', '\'').Trim();
    }

    private static string FoldVietnamese(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var normalized = text.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(ch switch
            {
                'đ' or 'Đ' => 'd',
                _ => char.ToLowerInvariant(ch)
            });
        }
        return Regex.Replace(sb.ToString().Normalize(NormalizationForm.FormC), @"\s+", " ").Trim();
    }

    private async Task<object> GetMyProfileAsync(Guid currentUserId, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == currentUserId)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.FullName,
                u.DateOfBirth,
                u.Address,
                u.CreatedAt,
                u.IsActive
            })
            .FirstOrDefaultAsync(ct);

        return user is null ? new { error = "Không tìm thấy hồ sơ người dùng." } : user;
    }

    private async Task<object> ListNotesAsync(Guid currentUserId, JsonElement args, CancellationToken ct)
    {
        var keyword = GetString(args, "keyword");
        var isPinned = GetBool(args, "isPinned");
        var onlyExpired = GetBool(args, "onlyExpired");
        var limit = ClampLimit(GetInt(args, "limit"), 20, 50);
        var now = DateTime.UtcNow;

        var query = _db.Notes.AsNoTracking()
            .Where(n => n.DeletedAt == null &&
                        (n.OwnerId == currentUserId || n.Shares.Any(s => s.UserId == currentUserId)));

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(n => EF.Functions.ILike(n.Title, $"%{term}%") || EF.Functions.ILike(n.Content, $"%{term}%"));
        }

        if (isPinned.HasValue)
            query = query.Where(n => n.IsPinned == isPinned.Value);

        if (onlyExpired == true)
            query = query.Where(n => n.ExpiresAt.HasValue && n.ExpiresAt.Value <= now);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.IsPinned)
            .ThenByDescending(n => n.UpdatedAt)
            .Take(limit)
            .Select(n => new
            {
                n.Id,
                n.Title,
                ContentPreview = n.Content.Length > 240 ? n.Content.Substring(0, 240) + "..." : n.Content,
                n.Color,
                n.IsPinned,
                n.ExpiresAt,
                IsExpired = n.ExpiresAt.HasValue && n.ExpiresAt.Value <= now,
                n.HasRecurringReminder,
                n.RecurrenceUnit,
                n.RecurrenceInterval,
                n.RecurrenceAt,
                n.UpdatedAt,
                CanManage = n.OwnerId == currentUserId,
                TodoCount = n.Todos.Count,
                CompletedTodoCount = n.Todos.Count(t => t.IsCompleted)
            })
            .ToListAsync(ct);

        return new { totalCount, items };
    }

    private async Task<object> GetNoteDetailAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var noteId = GetGuid(args, "noteId") ?? (pageContext?.ActiveEntityType == "note" ? pageContext.ActiveEntityId : null);
        var titleQuery = GetString(args, "titleQuery");
        var note = await FindAccessibleNoteAsync(currentUserId, noteId, titleQuery, includeTrash: false, ct);
        if (note is null)
            return new { found = false, message = "Không tìm thấy ghi chú khớp trong tài khoản của bạn." };

        var snapshot = await LoadActiveNoteSnapshotAsync(currentUserId, note.Id, ct);
        return snapshot is null ? new { found = false } : new { found = true, note = snapshot };
    }

    private async Task<object> ListTrashNotesAsync(Guid currentUserId, JsonElement args, CancellationToken ct)
    {
        var keyword = GetString(args, "keyword");
        var query = _db.Notes.AsNoTracking()
            .Where(n => n.DeletedAt != null && n.OwnerId == currentUserId);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(n => EF.Functions.ILike(n.Title, $"%{term}%") || EF.Functions.ILike(n.Content, $"%{term}%"));
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(n => n.DeletedAt)
            .Take(30)
            .Select(n => new
            {
                n.Id,
                n.Title,
                n.DeletedAt,
                n.UpdatedAt
            })
            .ToListAsync(ct);

        return new { totalCount, items };
    }

    private async Task<object> ListNoteSharesAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var noteId = GetGuid(args, "noteId") ?? (pageContext?.ActiveEntityType == "note" ? pageContext.ActiveEntityId : null);
        var noteTitle = GetString(args, "noteTitle");
        var note = await FindAccessibleNoteAsync(currentUserId, noteId, noteTitle, includeTrash: false, ct);
        if (note is null)
            return new { error = "Không tìm thấy ghi chú thuộc quyền truy cập của bạn." };

        if (!note.CanManage)
            return new { error = "Chỉ chủ sở hữu ghi chú mới được xem danh sách người được chia sẻ." };

        var shares = await _db.NoteShares.AsNoTracking()
            .Where(s => s.NoteId == note.Id)
            .Select(s => new
            {
                s.User.Username,
                s.User.FullName,
                Permission = s.Permission.ToString(),
                PermissionCode = (int)s.Permission,
                s.CreatedAt
            })
            .ToListAsync(ct);

        return new { noteId = note.Id, noteTitle = note.Title, shares };
    }

    private async Task<object> ListTodosAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var noteId = GetGuid(args, "noteId");
        var noteTitle = GetString(args, "noteTitle");
        if (!noteId.HasValue && !string.IsNullOrWhiteSpace(noteTitle))
        {
            var matchedNote = await FindAccessibleNoteAsync(currentUserId, null, noteTitle, includeTrash: false, ct);
            if (matchedNote is null)
                return new { totalCount = 0, items = Array.Empty<object>(), message = $"Không tìm thấy ghi chú '{noteTitle}'." };
            noteId = matchedNote.Id;
        }
        else if (!noteId.HasValue && string.Equals(GetString(args, "scope"), "current_page", StringComparison.OrdinalIgnoreCase) &&
                 pageContext?.ActiveEntityType == "note")
        {
            noteId = pageContext.ActiveEntityId;
        }

        var keyword = GetString(args, "keyword");
        var isCompleted = GetBool(args, "isCompleted");
        var priority = GetInt(args, "priority");
        var overdueOnly = GetBool(args, "overdueOnly");
        var fromDate = ParseDate(GetString(args, "fromDate"), endOfDay: false);
        var toDate = ParseDate(GetString(args, "toDate"), endOfDay: true);
        var limit = ClampLimit(GetInt(args, "limit"), 30, 60);
        var now = DateTime.UtcNow;

        var query = _db.Todos.AsNoTracking()
            .Where(t => t.Note.DeletedAt == null &&
                        (t.Note.OwnerId == currentUserId || t.Note.Shares.Any(s => s.UserId == currentUserId)));

        if (noteId.HasValue)
            query = query.Where(t => t.NoteId == noteId.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(t => EF.Functions.ILike(t.Title, $"%{term}%") ||
                                     (t.Description != null && EF.Functions.ILike(t.Description, $"%{term}%")));
        }

        if (isCompleted.HasValue)
            query = query.Where(t => t.IsCompleted == isCompleted.Value);

        if (priority is >= 1 and <= 4)
            query = query.Where(t => (int)t.Priority == priority.Value);

        if (overdueOnly == true)
            query = query.Where(t => !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value < now);

        if (fromDate.HasValue)
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value <= toDate.Value);

        var totalCount = await query.CountAsync(ct);
        var overdueCount = await query.CountAsync(t => !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value < now, ct);

        var items = await query
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
            .Take(limit)
            .Select(t => new
            {
                t.Id,
                t.NoteId,
                NoteTitle = t.Note.Title,
                t.Title,
                t.Description,
                t.IsCompleted,
                Priority = t.Priority.ToString(),
                PriorityCode = (int)t.Priority,
                t.DueDate,
                IsOverdue = !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value < now,
                t.CompletedAt
            })
            .ToListAsync(ct);

        return new { totalCount, overdueCount, items };
    }

    private async Task<object> ListNoteCommentsAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var noteId = GetGuid(args, "noteId") ?? (pageContext?.ActiveEntityType == "note" ? pageContext.ActiveEntityId : null);
        var noteTitle = GetString(args, "noteTitle");
        var note = await FindAccessibleNoteAsync(currentUserId, noteId, noteTitle, includeTrash: false, ct);
        if (note is null)
            return new { error = "Không tìm thấy ghi chú thuộc quyền truy cập của bạn." };

        var limit = ClampLimit(GetInt(args, "limit"), 25, 50);

        var comments = await (
            from c in _db.Comments.AsNoTracking()
            join u in _db.Users.AsNoTracking() on c.UserId equals u.Id
            where c.NoteId == note.Id && c.DeletedAt == null
            orderby c.CreatedAt descending
            select new
            {
                c.Id,
                c.Content,
                AuthorUsername = u.Username,
                AuthorFullName = u.FullName,
                CanEdit = c.UserId == currentUserId,
                c.CreatedAt,
                c.UpdatedAt
            })
            .Take(limit)
            .ToListAsync(ct);

        return new { noteId = note.Id, noteTitle = note.Title, comments };
    }

    private async Task<object> ListNotificationsAsync(Guid currentUserId, JsonElement args, CancellationToken ct)
    {
        var unreadOnly = GetBool(args, "unreadOnly") ?? false;
        var limit = ClampLimit(GetInt(args, "limit"), 20, 50);

        var query = _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == currentUserId);

        if (unreadOnly)
            query = query.Where(n => !n.IsRead);

        var totalCount = await query.CountAsync(ct);
        var unreadCount = await _db.Notifications.AsNoTracking()
            .CountAsync(n => n.UserId == currentUserId && !n.IsRead, ct);

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(limit)
            .Select(n => new
            {
                n.Id,
                Type = n.Type.ToString(),
                n.Title,
                n.Message,
                n.NoteId,
                n.CommentId,
                n.IsRead,
                n.CreatedAt
            })
            .ToListAsync(ct);

        return new { totalCount, unreadCount, items };
    }

    private async Task<object> ListWalletsAsync(Guid currentUserId, JsonElement args, CancellationToken ct)
    {
        var keyword = GetString(args, "keyword");
        var wallets = await GetAccessibleWalletSummariesAsync(currentUserId, ct);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            wallets = wallets
                .Where(w => w.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                            w.Type.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                            (w.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        return new { totalCount = wallets.Count, items = wallets };
    }

    private async Task<object> ListWalletTransactionsAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var accessible = await GetAccessibleWalletSummariesAsync(currentUserId, ct);
        var accessibleIds = accessible.Select(w => w.Id).ToHashSet();
        if (accessibleIds.Count == 0)
            return new { totalMatchedCount = 0, totalIncome = 0m, totalExpense = 0m, items = Array.Empty<object>() };

        var walletId = GetGuid(args, "walletId");
        var walletName = GetString(args, "walletName");

        if (!walletId.HasValue && !string.IsNullOrWhiteSpace(walletName))
        {
            var matched = await FindAccessibleWalletAsync(currentUserId, null, walletName, ct);
            if (matched is null)
                return new { totalMatchedCount = 0, message = $"Không tìm thấy ví '{walletName}'." };
            walletId = matched.Id;
        }
        else if (!walletId.HasValue && string.Equals(GetString(args, "scope"), "current_page", StringComparison.OrdinalIgnoreCase) &&
                 pageContext?.ActiveEntityType == "wallet")
        {
            walletId = pageContext.ActiveEntityId;
        }

        if (walletId.HasValue && !accessibleIds.Contains(walletId.Value))
            return new { error = "Bạn không có quyền truy cập ví này." };

        var type = GetInt(args, "type");
        var keyword = GetString(args, "keyword");
        var fromDate = ParseDate(GetString(args, "fromDate"), endOfDay: false);
        var toDate = ParseDate(GetString(args, "toDate"), endOfDay: true);
        var minAmount = GetDecimal(args, "minAmount");
        var maxAmount = GetDecimal(args, "maxAmount");
        var limit = ClampLimit(GetInt(args, "limit"), 25, 50);

        var query = _db.WalletTransactions.AsNoTracking()
            .Where(t => accessibleIds.Contains(t.WalletId));

        if (walletId.HasValue)
            query = query.Where(t => t.WalletId == walletId.Value);

        if (type is 1 or 2)
            query = query.Where(t => (int)t.Type == type.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(t => t.Description != null && EF.Functions.ILike(t.Description, $"%{term}%"));
        }

        if (fromDate.HasValue)
            query = query.Where(t => t.TransactionDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(t => t.TransactionDate <= toDate.Value);

        if (minAmount.HasValue)
            query = query.Where(t => t.Amount >= minAmount.Value);

        if (maxAmount.HasValue)
            query = query.Where(t => t.Amount <= maxAmount.Value);

        var totalMatchedCount = await query.CountAsync(ct);
        var totalIncome = await query
            .Where(t => t.Type == WalletTransactionType.Income)
            .SumAsync(t => (decimal?)t.Amount, ct) ?? 0m;
        var totalExpense = await query
            .Where(t => t.Type == WalletTransactionType.Expense)
            .SumAsync(t => (decimal?)t.Amount, ct) ?? 0m;

        var walletNameById = accessible.ToDictionary(w => w.Id, w => new { w.Name, w.Currency });

        var rawItems = await query
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
            .Take(limit)
            .Select(t => new
            {
                t.Id,
                t.WalletId,
                t.Type,
                t.Amount,
                t.Description,
                t.TransactionDate,
                t.CreatedAt
            })
            .ToListAsync(ct);

        var items = rawItems.Select(t =>
        {
            var meta = walletNameById.GetValueOrDefault(t.WalletId);
            return new
            {
                t.Id,
                t.WalletId,
                WalletName = meta?.Name ?? "Ví",
                Currency = meta?.Currency ?? "VND",
                Type = t.Type == WalletTransactionType.Income ? "Thu nhập" : "Chi phí",
                TypeCode = (int)t.Type,
                t.Amount,
                t.Description,
                t.TransactionDate
            };
        }).ToList();

        return new
        {
            totalMatchedCount,
            totalIncome,
            totalExpense,
            netChange = totalIncome - totalExpense,
            items
        };
    }

    private async Task<object> GetWalletStatisticsAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var accessible = await GetAccessibleWalletSummariesAsync(currentUserId, ct);
        if (accessible.Count == 0)
            return new { wallets = Array.Empty<object>(), message = "Bạn chưa có ví nào." };

        var walletId = GetGuid(args, "walletId");
        var walletName = GetString(args, "walletName");

        if (!walletId.HasValue && !string.IsNullOrWhiteSpace(walletName))
        {
            var matched = await FindAccessibleWalletAsync(currentUserId, null, walletName, ct);
            if (matched is null)
                return new { error = $"Không tìm thấy ví '{walletName}' trong tài khoản của bạn." };
            walletId = matched.Id;
        }
        else if (!walletId.HasValue && string.Equals(GetString(args, "scope"), "current_page", StringComparison.OrdinalIgnoreCase) &&
                 pageContext?.ActiveEntityType == "wallet")
        {
            walletId = pageContext.ActiveEntityId;
        }

        var fromDate = ParseDate(GetString(args, "fromDate"), endOfDay: false);
        var toDate = ParseDate(GetString(args, "toDate"), endOfDay: true);

        var targetWallets = walletId.HasValue
            ? accessible.Where(w => w.Id == walletId.Value).ToList()
            : accessible;

        if (targetWallets.Count == 0)
            return new { error = "Bạn không có quyền xem thống kê của ví này." };

        var targetIds = targetWallets.Select(w => w.Id).ToList();
        var txQuery = _db.WalletTransactions.AsNoTracking()
            .Where(t => targetIds.Contains(t.WalletId));

        if (fromDate.HasValue)
            txQuery = txQuery.Where(t => t.TransactionDate >= fromDate.Value);
        if (toDate.HasValue)
            txQuery = txQuery.Where(t => t.TransactionDate <= toDate.Value);

        var grouped = await txQuery
            .GroupBy(t => new { t.WalletId, t.Type })
            .Select(g => new
            {
                g.Key.WalletId,
                g.Key.Type,
                Total = g.Sum(x => x.Amount),
                Count = g.Count()
            })
            .ToListAsync(ct);

        var perWallet = targetWallets.Select(w =>
        {
            var income = grouped.FirstOrDefault(g => g.WalletId == w.Id && g.Type == WalletTransactionType.Income)?.Total ?? 0m;
            var expense = grouped.FirstOrDefault(g => g.WalletId == w.Id && g.Type == WalletTransactionType.Expense)?.Total ?? 0m;
            var count = grouped.Where(g => g.WalletId == w.Id).Sum(g => g.Count);
            decimal? budgetUsedPct = w.MonthlyBudget is > 0
                ? Math.Round(expense * 100m / w.MonthlyBudget.Value, 2)
                : null;

            return new
            {
                w.Id,
                w.Name,
                w.Currency,
                w.CurrentBalance,
                w.InitialBalance,
                w.MonthlyBudget,
                TotalIncome = income,
                TotalExpense = expense,
                NetChange = income - expense,
                TransactionCount = count,
                BudgetUsagePercent = budgetUsedPct
            };
        }).ToList();

        var totalsByCurrency = perWallet
            .GroupBy(w => w.Currency)
            .Select(g => new
            {
                Currency = g.Key,
                WalletCount = g.Count(),
                TotalCurrentBalance = g.Sum(x => x.CurrentBalance),
                TotalIncome = g.Sum(x => x.TotalIncome),
                TotalExpense = g.Sum(x => x.TotalExpense),
                TotalNetChange = g.Sum(x => x.NetChange)
            })
            .ToList();

        return new
        {
            fromDate,
            toDate,
            wallets = perWallet,
            totalsByCurrency
        };
    }

    private async Task<object> GetOverviewReportAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var rawDomain = (GetString(args, "domain") ?? "all").Trim().ToLowerInvariant();
        var rawPeriod = (GetString(args, "period") ?? string.Empty).Trim().ToLowerInvariant();
        var fromStr = GetString(args, "fromDate");
        var toStr = GetString(args, "toDate");
        var fromDate = ParseDate(fromStr, endOfDay: false);
        var toDate = ParseDate(toStr, endOfDay: false);

        if (string.IsNullOrWhiteSpace(rawPeriod))
            rawPeriod = (fromDate.HasValue && toDate.HasValue) ? "custom" : "month";

        var walletId = GetGuid(args, "walletId");
        var walletName = GetString(args, "walletName");
        string? selectedWalletName = null;

        if (walletId.HasValue || !string.IsNullOrWhiteSpace(walletName))
        {
            var matched = await FindAccessibleWalletAsync(currentUserId, walletId, walletName, ct);
            if (matched is null)
                return new { error = "Không tìm thấy ví thuộc quyền truy cập của bạn." };
            walletId = matched.Id;
            selectedWalletName = matched.Name;
        }
        else if (string.Equals(GetString(args, "scope"), "current_page", StringComparison.OrdinalIgnoreCase) &&
                 pageContext?.ActiveEntityType == "wallet" &&
                 pageContext.ActiveEntityId is Guid activeWalletId)
        {
            var matched = await FindAccessibleWalletAsync(currentUserId, activeWalletId, null, ct);
            if (matched is not null)
            {
                walletId = matched.Id;
                selectedWalletName = matched.Name;
            }
        }

        var tzOffset = GetInt(args, "tzOffsetMinutes") ?? -420;
        var report = await _reportService.GetOverviewAsync(
            currentUserId,
            new OverviewReportQuery
            {
                Period = rawPeriod,
                FromDate = fromDate,
                ToDate = toDate,
                WalletId = walletId,
                TzOffsetMinutes = tzOffset
            },
            ct);

        var includeAll = rawDomain is "" or "all" or "overview";
        return new
        {
            report.Period,
            report.FromDateUtc,
            report.ToDateUtc,
            report.BucketUnit,
            selectedWallet = selectedWalletName ?? "Tất cả ví",
            notes = includeAll || rawDomain == "notes"
                ? new
                {
                    report.Notes.TotalInPeriod,
                    report.Notes.PinnedCount,
                    report.Notes.SharedWithMeCount,
                    report.Notes.ExpiredCount,
                    report.Notes.ActiveCount,
                    report.Notes.PieSlices,
                    report.Notes.BarSeries,
                    items = report.Notes.Items.Take(15).ToList()
                }
                : null,
            todos = includeAll || rawDomain == "todos"
                ? new
                {
                    report.Todos.TotalInPeriod,
                    report.Todos.CompletedCount,
                    report.Todos.PendingCount,
                    report.Todos.OverdueCount,
                    report.Todos.UrgentCount,
                    report.Todos.CompletionRate,
                    report.Todos.PieSlices,
                    report.Todos.PrioritySlices,
                    report.Todos.BarSeries,
                    items = report.Todos.Items.Take(15).ToList()
                }
                : null,
            wallets = includeAll || rawDomain == "wallets"
                ? new
                {
                    report.Wallets.TotalWallets,
                    report.Wallets.PrimaryCurrency,
                    report.Wallets.TotalBalancePrimaryCurrency,
                    report.Wallets.OverBudgetOrNegativeCount,
                    report.Wallets.TotalIncomeInPeriod,
                    report.Wallets.TotalExpenseInPeriod,
                    report.Wallets.CurrencyTotals,
                    report.Wallets.PieSlices,
                    report.Wallets.BarSeries,
                    items = report.Wallets.Items.Take(15).ToList()
                }
                : null,
            transactions = includeAll || rawDomain == "transactions"
                ? new
                {
                    report.Transactions.TotalCount,
                    report.Transactions.Currency,
                    report.Transactions.TotalIncome,
                    report.Transactions.TotalExpense,
                    report.Transactions.NetChange,
                    report.Transactions.AverageExpense,
                    report.Transactions.PieSlices,
                    report.Transactions.BarSeries,
                    items = report.Transactions.Items.Take(15).ToList()
                }
                : null
        };
    }

    private async Task<object> ListWalletTransfersAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var accessible = await GetAccessibleWalletSummariesAsync(currentUserId, ct);
        var accessibleIds = accessible.Select(w => w.Id).ToHashSet();
        if (accessibleIds.Count == 0)
            return new { totalCount = 0, items = Array.Empty<object>() };

        var walletId = GetGuid(args, "walletId");
        var walletName = GetString(args, "walletName");

        if (!walletId.HasValue && !string.IsNullOrWhiteSpace(walletName))
        {
            var matched = await FindAccessibleWalletAsync(currentUserId, null, walletName, ct);
            if (matched is null)
                return new { totalCount = 0, message = $"Không tìm thấy ví '{walletName}'." };
            walletId = matched.Id;
        }
        else if (!walletId.HasValue && pageContext?.ActiveEntityType == "wallet")
        {
            walletId = pageContext.ActiveEntityId;
        }

        if (walletId.HasValue && !accessibleIds.Contains(walletId.Value))
            return new { error = "Bạn không có quyền xem lịch sử chuyển tiền của ví này." };

        var fromDate = ParseDate(GetString(args, "fromDate"), endOfDay: false);
        var toDate = ParseDate(GetString(args, "toDate"), endOfDay: true);
        var limit = ClampLimit(GetInt(args, "limit"), 20, 40);

        var query = _db.WalletTransfers.AsNoTracking()
            .Where(t => accessibleIds.Contains(t.FromWalletId) || accessibleIds.Contains(t.ToWalletId));

        if (walletId.HasValue)
            query = query.Where(t => t.FromWalletId == walletId.Value || t.ToWalletId == walletId.Value);

        if (fromDate.HasValue)
            query = query.Where(t => t.TransferDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(t => t.TransferDate <= toDate.Value);

        var totalCount = await query.CountAsync(ct);
        var raw = await query
            .OrderByDescending(t => t.TransferDate)
            .ThenByDescending(t => t.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);

        var walletIds = raw.SelectMany(t => new[] { t.FromWalletId, t.ToWalletId }).Distinct().ToList();
        var walletNames = await _db.Wallets.AsNoTracking()
            .Where(w => walletIds.Contains(w.Id))
            .Select(w => new { w.Id, w.Name, w.Currency })
            .ToDictionaryAsync(w => w.Id, ct);

        var items = raw.Select(t => new
        {
            t.Id,
            t.FromWalletId,
            FromWalletName = walletNames.GetValueOrDefault(t.FromWalletId)?.Name ?? "Ví khác",
            t.ToWalletId,
            ToWalletName = walletNames.GetValueOrDefault(t.ToWalletId)?.Name ?? "Ví khác",
            Currency = walletNames.GetValueOrDefault(t.FromWalletId)?.Currency ?? "VND",
            t.Amount,
            t.Description,
            t.TransferDate
        }).ToList();

        return new { totalCount, items };
    }

    private async Task<object> ListWalletMembersAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var walletId = GetGuid(args, "walletId") ?? (pageContext?.ActiveEntityType == "wallet" ? pageContext.ActiveEntityId : null);
        var walletName = GetString(args, "walletName");
        var wallet = await FindAccessibleWalletAsync(currentUserId, walletId, walletName, ct);
        if (wallet is null)
            return new { error = "Không tìm thấy ví thuộc quyền truy cập của bạn." };

        var members = await (
            from m in _db.WalletMembers.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.WalletId == wallet.Id && m.IsActive
            orderby m.Role, m.JoinedAt
            select new
            {
                u.Username,
                u.FullName,
                Role = m.Role.ToString(),
                RoleCode = (int)m.Role,
                m.JoinedAt
            })
            .ToListAsync(ct);

        return new { walletId = wallet.Id, walletName = wallet.Name, members };
    }

    private async Task<object> ListWalletAuditLogsAsync(
        Guid currentUserId,
        JsonElement args,
        ShAgentPageContext? pageContext,
        CancellationToken ct)
    {
        var walletId = GetGuid(args, "walletId") ?? (pageContext?.ActiveEntityType == "wallet" ? pageContext.ActiveEntityId : null);
        var walletName = GetString(args, "walletName");
        var wallet = await FindAccessibleWalletAsync(currentUserId, walletId, walletName, ct);
        if (wallet is null)
            return new { error = "Không tìm thấy ví thuộc quyền truy cập của bạn." };

        var action = GetString(args, "action");
        var entityType = GetString(args, "entityType");
        var limit = ClampLimit(GetInt(args, "limit"), 20, 30);

        var query = _db.WalletAuditLogs.AsNoTracking()
            .Where(l => l.WalletId == wallet.Id);

        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(l => l.Action == action.Trim());

        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(l => l.EntityType == entityType.Trim());

        var totalCount = await query.CountAsync(ct);
        var logs = await (
            from l in query
            join u in _db.Users.AsNoTracking() on l.UserId equals u.Id into usersGroup
            from u in usersGroup.DefaultIfEmpty()
            orderby l.CreatedAt descending
            select new
            {
                l.Id,
                l.Action,
                l.EntityType,
                l.EntityId,
                Actor = u != null ? (u.FullName ?? u.Username) : null,
                l.OldValue,
                l.NewValue,
                l.CreatedAt
            })
            .Take(limit)
            .ToListAsync(ct);

        return new { walletId = wallet.Id, walletName = wallet.Name, totalCount, items = logs };
    }

    private async Task<object> GlobalSearchAsync(Guid currentUserId, JsonElement args, CancellationToken ct)
    {
        var term = (GetString(args, "keyword") ?? string.Empty).Trim();
        if (term.Length < 1)
            return new { error = "Vui lòng cung cấp từ khóa tìm kiếm." };

        var notes = await _db.Notes.AsNoTracking()
            .Where(x => x.DeletedAt == null &&
                        (x.OwnerId == currentUserId || x.Shares.Any(s => s.UserId == currentUserId)) &&
                        (EF.Functions.ILike(x.Title, $"%{term}%") || EF.Functions.ILike(x.Content, $"%{term}%")))
            .OrderByDescending(x => x.UpdatedAt)
            .Take(10)
            .Select(x => new { x.Id, x.Title, x.UpdatedAt })
            .ToListAsync(ct);

        var todos = await _db.Todos.AsNoTracking()
            .Where(x => x.Note.DeletedAt == null &&
                        (x.Note.OwnerId == currentUserId || x.Note.Shares.Any(s => s.UserId == currentUserId)) &&
                        (EF.Functions.ILike(x.Title, $"%{term}%") ||
                         (x.Description != null && EF.Functions.ILike(x.Description, $"%{term}%"))))
            .OrderBy(x => x.DueDate)
            .Take(10)
            .Select(x => new { x.Id, x.NoteId, x.Title, x.DueDate, x.IsCompleted })
            .ToListAsync(ct);

        var accessibleWallets = await GetAccessibleWalletSummariesAsync(currentUserId, ct);
        var accessibleWalletIds = accessibleWallets.Select(w => w.Id).ToList();

        var wallets = accessibleWallets
            .Where(w => w.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        (w.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
            .Take(10)
            .Select(w => new { w.Id, w.Name, w.Currency, w.CurrentBalance })
            .ToList();

        var transactions = accessibleWalletIds.Count == 0
            ? []
            : await _db.WalletTransactions.AsNoTracking()
                .Where(x => accessibleWalletIds.Contains(x.WalletId) &&
                            x.Description != null && EF.Functions.ILike(x.Description, $"%{term}%"))
                .OrderByDescending(x => x.TransactionDate)
                .Take(10)
                .Select(x => new { x.Id, x.WalletId, x.Description, x.Amount, TypeCode = (int)x.Type, x.TransactionDate })
                .ToListAsync(ct);

        var notifications = await _db.Notifications.AsNoTracking()
            .Where(x => x.UserId == currentUserId &&
                        (EF.Functions.ILike(x.Title, $"%{term}%") || EF.Functions.ILike(x.Message, $"%{term}%")))
            .OrderByDescending(x => x.CreatedAt)
            .Take(10)
            .Select(x => new { x.Id, x.Title, x.Message, x.NoteId, x.IsRead, x.CreatedAt })
            .ToListAsync(ct);

        return new { keyword = term, notes, todos, wallets, transactions, notifications };
    }

    private async Task<object?> LoadActiveNoteSnapshotAsync(Guid currentUserId, Guid noteId, CancellationToken ct)
    {
        var raw = await _db.Notes.AsNoTracking()
            .Where(n => n.Id == noteId && n.DeletedAt == null &&
                        (n.OwnerId == currentUserId || n.Shares.Any(s => s.UserId == currentUserId)))
            .Select(n => new
            {
                n.Id,
                n.OwnerId,
                n.Title,
                n.Content,
                n.Color,
                n.IsPinned,
                n.ExpiresAt,
                n.HasRecurringReminder,
                n.RecurrenceUnit,
                n.RecurrenceInterval,
                n.RecurrenceAt,
                n.UpdatedAt,
                SharedPermission = n.Shares
                    .Where(s => s.UserId == currentUserId)
                    .Select(s => (NotePermission?)s.Permission)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

        if (raw is null) return null;

        var isOwner = raw.OwnerId == currentUserId;
        var canEdit = isOwner || raw.SharedPermission == NotePermission.Editor;
        var canComment = canEdit || raw.SharedPermission == NotePermission.Commenter;

        var todos = await _db.Todos.AsNoTracking()
            .Where(t => t.NoteId == noteId)
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.Position)
            .Take(30)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.IsCompleted,
                PriorityCode = (int)t.Priority,
                t.DueDate
            })
            .ToListAsync(ct);

        var comments = await (
            from c in _db.Comments.AsNoTracking()
            join u in _db.Users.AsNoTracking() on c.UserId equals u.Id
            where c.NoteId == noteId && c.DeletedAt == null
            orderby c.CreatedAt descending
            select new
            {
                c.Id,
                c.Content,
                Author = u.FullName ?? u.Username,
                CanEdit = c.UserId == currentUserId,
                c.CreatedAt
            })
            .Take(20)
            .ToListAsync(ct);

        return new
        {
            raw.Id,
            raw.Title,
            raw.Content,
            raw.Color,
            raw.IsPinned,
            raw.ExpiresAt,
            raw.HasRecurringReminder,
            raw.RecurrenceUnit,
            raw.RecurrenceInterval,
            raw.RecurrenceAt,
            raw.UpdatedAt,
            Permission = isOwner ? "Owner" : (raw.SharedPermission?.ToString() ?? "Viewer"),
            CanManage = isOwner,
            CanEdit = canEdit,
            CanComment = canComment,
            Todos = todos,
            Comments = comments
        };
    }

    private async Task<object?> LoadActiveWalletSnapshotAsync(Guid currentUserId, Guid walletId, CancellationToken ct)
    {
        var wallet = await FindAccessibleWalletAsync(currentUserId, walletId, null, ct);
        if (wallet is null) return null;

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var monthIncome = await _db.WalletTransactions.AsNoTracking()
            .Where(t => t.WalletId == wallet.Id && t.Type == WalletTransactionType.Income && t.TransactionDate >= monthStart)
            .SumAsync(t => (decimal?)t.Amount, ct) ?? 0m;

        var monthExpense = await _db.WalletTransactions.AsNoTracking()
            .Where(t => t.WalletId == wallet.Id && t.Type == WalletTransactionType.Expense && t.TransactionDate >= monthStart)
            .SumAsync(t => (decimal?)t.Amount, ct) ?? 0m;

        var recentTransactions = await _db.WalletTransactions.AsNoTracking()
            .Where(t => t.WalletId == wallet.Id)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
            .Take(15)
            .Select(t => new
            {
                t.Id,
                Type = t.Type == WalletTransactionType.Income ? "Thu nhập" : "Chi phí",
                TypeCode = (int)t.Type,
                t.Amount,
                t.Description,
                t.TransactionDate
            })
            .ToListAsync(ct);

        return new
        {
            wallet.Id,
            wallet.Name,
            wallet.Type,
            wallet.Currency,
            wallet.InitialBalance,
            wallet.CurrentBalance,
            wallet.MonthlyBudget,
            wallet.AllowNegativeBalance,
            wallet.Description,
            Role = wallet.Role.ToString(),
            CanManage = wallet.Role == WalletMemberRole.Owner,
            CanEdit = wallet.Role != WalletMemberRole.Viewer,
            CurrentMonthIncome = monthIncome,
            CurrentMonthExpense = monthExpense,
            RecentTransactions = recentTransactions
        };
    }

    private async Task<List<AccessibleWalletSummary>> GetAccessibleWalletSummariesAsync(Guid currentUserId, CancellationToken ct)
    {
        var memberships = await _db.WalletMembers.AsNoTracking()
            .Where(m => m.UserId == currentUserId && m.IsActive)
            .Select(m => new { m.WalletId, m.Role })
            .ToListAsync(ct);

        var roleByWallet = memberships
            .GroupBy(m => m.WalletId)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => (int)x.Role).First().Role);

        var memberWalletIds = roleByWallet.Keys.ToHashSet();

        var wallets = await _db.Wallets.AsNoTracking()
            .Where(w => w.IsActive && (w.OwnerId == currentUserId || memberWalletIds.Contains(w.Id)))
            .OrderByDescending(w => w.UpdatedAt)
            .Select(w => new
            {
                w.Id,
                w.OwnerId,
                w.Name,
                w.Type,
                w.Currency,
                w.InitialBalance,
                w.CurrentBalance,
                w.MonthlyBudget,
                w.AllowNegativeBalance,
                w.Description
            })
            .ToListAsync(ct);

        return wallets.Select(w =>
        {
            var role = w.OwnerId == currentUserId
                ? WalletMemberRole.Owner
                : roleByWallet.GetValueOrDefault(w.Id, WalletMemberRole.Viewer);

            return new AccessibleWalletSummary(
                w.Id,
                w.Name,
                w.Type,
                w.Currency,
                w.InitialBalance,
                w.CurrentBalance,
                w.MonthlyBudget,
                w.AllowNegativeBalance,
                w.Description,
                role,
                role == WalletMemberRole.Owner);
        }).ToList();
    }

    private async Task<AccessibleNoteSummary?> FindAccessibleNoteAsync(
        Guid currentUserId,
        Guid? noteId,
        string? titleQuery,
        bool includeTrash,
        CancellationToken ct)
    {
        var baseQuery = _db.Notes.AsNoTracking()
            .Where(n => includeTrash
                ? (n.DeletedAt != null && n.OwnerId == currentUserId)
                : (n.DeletedAt == null && (n.OwnerId == currentUserId || n.Shares.Any(s => s.UserId == currentUserId))));

        if (noteId.HasValue)
        {
            var byId = await baseQuery
                .Where(n => n.Id == noteId.Value)
                .Select(n => new
                {
                    n.Id,
                    Title = string.IsNullOrWhiteSpace(n.Title) ? "Ghi chú không tiêu đề" : n.Title,
                    n.OwnerId,
                    Perm = n.Shares.Where(s => s.UserId == currentUserId).Select(s => (NotePermission?)s.Permission).FirstOrDefault()
                })
                .FirstOrDefaultAsync(ct);

            if (byId is not null)
            {
                var isOwner = byId.OwnerId == currentUserId;
                return new AccessibleNoteSummary(
                    byId.Id,
                    byId.Title,
                    byId.OwnerId,
                    isOwner,
                    isOwner || byId.Perm == NotePermission.Editor,
                    isOwner || byId.Perm == NotePermission.Editor || byId.Perm == NotePermission.Commenter);
            }
        }

        if (string.IsNullOrWhiteSpace(titleQuery))
            return null;

        var candidates = await baseQuery
            .OrderByDescending(n => n.UpdatedAt)
            .Take(100)
            .Select(n => new
            {
                n.Id,
                Title = string.IsNullOrWhiteSpace(n.Title) ? "Ghi chú không tiêu đề" : n.Title,
                n.OwnerId,
                Perm = n.Shares.Where(s => s.UserId == currentUserId).Select(s => (NotePermission?)s.Permission).FirstOrDefault()
            })
            .ToListAsync(ct);

        var needle = titleQuery.Trim();
        var best = candidates.FirstOrDefault(c => string.Equals(c.Title.Trim(), needle, StringComparison.OrdinalIgnoreCase))
                   ?? candidates.FirstOrDefault(c => c.Title.Contains(needle, StringComparison.OrdinalIgnoreCase));

        if (best is null) return null;

        var owner = best.OwnerId == currentUserId;
        return new AccessibleNoteSummary(
            best.Id,
            best.Title,
            best.OwnerId,
            owner,
            owner || best.Perm == NotePermission.Editor,
            owner || best.Perm == NotePermission.Editor || best.Perm == NotePermission.Commenter);
    }

    private async Task<AccessibleWalletSummary?> FindAccessibleWalletAsync(
        Guid currentUserId,
        Guid? walletId,
        string? nameQuery,
        CancellationToken ct)
    {
        var wallets = await GetAccessibleWalletSummariesAsync(currentUserId, ct);
        if (walletId.HasValue)
        {
            var byId = wallets.FirstOrDefault(w => w.Id == walletId.Value);
            if (byId is not null) return byId;
        }

        if (string.IsNullOrWhiteSpace(nameQuery))
            return null;

        var needle = nameQuery.Trim();
        return wallets.FirstOrDefault(w => string.Equals(w.Name.Trim(), needle, StringComparison.OrdinalIgnoreCase))
               ?? wallets.FirstOrDefault(w => w.Name.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    private static string? GetString(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        if (!args.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null) return null;
        return prop.ValueKind == JsonValueKind.String ? prop.GetString() : prop.ToString();
    }

    private static Guid? GetGuid(JsonElement args, string name)
    {
        var raw = GetString(args, name);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private static bool? GetBool(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        if (!args.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null) return null;
        if (prop.ValueKind == JsonValueKind.True) return true;
        if (prop.ValueKind == JsonValueKind.False) return false;
        if (prop.ValueKind == JsonValueKind.String && bool.TryParse(prop.GetString(), out var parsed)) return parsed;
        return null;
    }

    private static int? GetInt(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        if (!args.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null) return null;
        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out var val)) return val;
        if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)) return parsed;
        return null;
    }

    private static decimal? GetDecimal(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        if (!args.TryGetProperty(name, out var prop) || prop.ValueKind == JsonValueKind.Null) return null;
        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetDecimal(out var val)) return val;
        if (prop.ValueKind == JsonValueKind.String && decimal.TryParse(prop.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)) return parsed;
        return null;
    }

    private static int ClampLimit(int? value, int defaultLimit, int maxLimit)
        => value.HasValue ? Math.Clamp(value.Value, 1, maxLimit) : defaultLimit;

    private static DateTime? ParseDate(string? raw, bool endOfDay)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!DateTimeOffset.TryParse(raw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dto))
            return null;

        var utc = dto.UtcDateTime;
        if (endOfDay && raw.Trim().Length <= 10)
            return utc.Date.AddDays(1).AddTicks(-1);

        return utc;
    }

    private sealed record AccessibleNoteSummary(
        Guid Id,
        string Title,
        Guid OwnerId,
        bool CanManage,
        bool CanEdit,
        bool CanComment);

    private sealed record AccessibleWalletSummary(
        Guid Id,
        string Name,
        string Type,
        string Currency,
        decimal InitialBalance,
        decimal CurrentBalance,
        decimal? MonthlyBudget,
        bool AllowNegativeBalance,
        string? Description,
        WalletMemberRole Role,
        bool CanManage);
}

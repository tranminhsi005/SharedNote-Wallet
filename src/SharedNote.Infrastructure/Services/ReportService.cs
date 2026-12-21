using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SharedNote.Application.DTOs.Reports;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Domain.Enums;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Services;

public sealed class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<OverviewReportResponse> GetOverviewAsync(
        Guid currentUserId,
        OverviewReportQuery query,
        CancellationToken cancellationToken = default)
    {
        // Browser getTimezoneOffset() is UTC - Local (e.g. UTC+7 => -420).
        var clampedTz = Math.Clamp(query.TzOffsetMinutes, -840, 840);
        var localOffset = TimeSpan.FromMinutes(-clampedTz);
        var nowUtc = DateTime.UtcNow;
        var nowLocal = nowUtc.Add(localOffset);

        var normalizedPeriod = NormalizePeriod(query.Period);
        var (fromLocalDate, toLocalDate) = ResolveLocalDateRange(normalizedPeriod, query.FromDate, query.ToDate, localOffset, nowLocal);

        var fromUtc = DateTime.SpecifyKind(fromLocalDate.Date.Subtract(localOffset), DateTimeKind.Utc);
        var toUtc = DateTime.SpecifyKind(toLocalDate.Date.AddDays(1).AddTicks(-1).Subtract(localOffset), DateTimeKind.Utc);

        var (bucketUnit, buckets) = BuildTimeBuckets(normalizedPeriod, fromLocalDate, toLocalDate);

        // 1. Notes (owned or shared, non-deleted, created or updated within range)
        var rawNotes = await _db.Notes.AsNoTracking()
            .Where(n => n.DeletedAt == null &&
                        (n.OwnerId == currentUserId || n.Shares.Any(s => s.UserId == currentUserId)) &&
                        ((n.CreatedAt >= fromUtc && n.CreatedAt <= toUtc) ||
                         (n.UpdatedAt >= fromUtc && n.UpdatedAt <= toUtc)))
            .OrderByDescending(n => n.UpdatedAt)
            .Select(n => new
            {
                n.Id,
                Title = string.IsNullOrWhiteSpace(n.Title) ? "Ghi chú không tiêu đề" : n.Title,
                n.OwnerId,
                n.IsPinned,
                n.CreatedAt,
                n.UpdatedAt,
                n.ExpiresAt,
                TodoCount = n.Todos.Count
            })
            .ToListAsync(cancellationToken);

        var notesSection = BuildNotesSection(rawNotes.Select(n => new NoteRow(
            n.Id,
            n.Title,
            n.OwnerId != currentUserId,
            n.IsPinned,
            n.ExpiresAt.HasValue && n.ExpiresAt.Value <= nowUtc,
            n.CreatedAt,
            n.UpdatedAt,
            n.ExpiresAt,
            n.TodoCount)).ToList(), buckets, localOffset);

        // 2. Todos (on accessible non-deleted notes, due in range OR no due date & created in range)
        var rawTodos = await _db.Todos.AsNoTracking()
            .Where(t => t.Note.DeletedAt == null &&
                        (t.Note.OwnerId == currentUserId || t.Note.Shares.Any(s => s.UserId == currentUserId)) &&
                        ((t.DueDate.HasValue && t.DueDate.Value >= fromUtc && t.DueDate.Value <= toUtc) ||
                         (!t.DueDate.HasValue && t.CreatedAt >= fromUtc && t.CreatedAt <= toUtc)))
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate ?? t.CreatedAt)
            .Select(t => new
            {
                t.Id,
                t.NoteId,
                NoteTitle = string.IsNullOrWhiteSpace(t.Note.Title) ? "Ghi chú không tiêu đề" : t.Note.Title,
                t.Title,
                t.IsCompleted,
                Priority = (int)t.Priority,
                t.DueDate,
                t.CreatedAt,
                t.CompletedAt
            })
            .ToListAsync(cancellationToken);

        var todosSection = BuildTodosSection(rawTodos.Select(t => new TodoRow(
            t.Id,
            t.NoteId,
            t.NoteTitle,
            t.Title,
            t.IsCompleted,
            !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value < nowUtc,
            t.Priority,
            t.DueDate,
            t.CreatedAt,
            t.CompletedAt)).ToList(), buckets, localOffset);

        // 3. Wallets (active accessible wallets)
        var memberWalletIds = await _db.WalletMembers.AsNoTracking()
            .Where(m => m.UserId == currentUserId && m.IsActive)
            .Select(m => m.WalletId)
            .ToListAsync(cancellationToken);
        var memberWalletSet = memberWalletIds.ToHashSet();

        var accessibleWallets = await _db.Wallets.AsNoTracking()
            .Where(w => w.IsActive && (w.OwnerId == currentUserId || memberWalletSet.Contains(w.Id)))
            .OrderByDescending(w => w.UpdatedAt)
            .Select(w => new
            {
                w.Id,
                w.Name,
                w.Type,
                w.Currency,
                w.InitialBalance,
                w.CurrentBalance,
                w.MonthlyBudget
            })
            .ToListAsync(cancellationToken);

        var accessibleWalletIds = accessibleWallets.Select(w => w.Id).ToHashSet();
        var hasSelectedWallet = query.WalletId.HasValue && accessibleWalletIds.Contains(query.WalletId.Value);
        var filteredWalletIds = hasSelectedWallet
            ? new HashSet<Guid> { query.WalletId!.Value }
            : accessibleWalletIds;

        // 4. Transactions in period across accessible (or selected) wallets
        var rawTransactions = filteredWalletIds.Count == 0
            ? []
            : await _db.WalletTransactions.AsNoTracking()
                .Where(tx => filteredWalletIds.Contains(tx.WalletId) &&
                             tx.TransactionDate >= fromUtc &&
                             tx.TransactionDate <= toUtc)
                .OrderByDescending(tx => tx.TransactionDate)
                .ThenByDescending(tx => tx.CreatedAt)
                .Select(tx => new
                {
                    tx.Id,
                    tx.WalletId,
                    Type = (int)tx.Type,
                    tx.Amount,
                    Description = tx.Description ?? "Giao dịch",
                    tx.TransactionDate
                })
                .ToListAsync(cancellationToken);

        var reportWallets = hasSelectedWallet
            ? accessibleWallets.Where(w => w.Id == query.WalletId!.Value).ToList()
            : accessibleWallets;

        var walletRows = reportWallets.Select(w => new WalletRow(
            w.Id,
            w.Name,
            w.Type,
            w.Currency,
            w.InitialBalance,
            w.CurrentBalance,
            w.MonthlyBudget)).ToList();

        var txAggRows = rawTransactions.Select(tx => new TransactionAggRow(tx.WalletId, tx.Type, tx.Amount)).ToList();
        var (walletsSection, primaryCurrency) = BuildWalletsSection(walletRows, txAggRows);

        var walletLookup = accessibleWallets.ToDictionary(w => w.Id, w => new { w.Name, w.Currency });
        var txRows = rawTransactions.Select(t =>
        {
            var meta = walletLookup.GetValueOrDefault(t.WalletId);
            return new TransactionReportItem
            {
                Id = t.Id,
                WalletId = t.WalletId,
                WalletName = meta?.Name ?? "Ví",
                Currency = meta?.Currency ?? primaryCurrency,
                Type = t.Type,
                Amount = t.Amount,
                Description = t.Description,
                TransactionDate = t.TransactionDate
            };
        }).ToList();

        var txSection = BuildTransactionsSection(txRows, primaryCurrency, buckets, localOffset);

        return new OverviewReportResponse
        {
            Period = normalizedPeriod,
            FromDateUtc = fromUtc,
            ToDateUtc = toUtc,
            BucketUnit = bucketUnit,
            Notes = notesSection,
            Todos = todosSection,
            Wallets = walletsSection,
            Transactions = txSection
        };
    }

    private static (WalletsReportSection Section, string PrimaryCurrency) BuildWalletsSection(
        List<WalletRow> reportWallets,
        List<TransactionAggRow> transactions)
    {
        var walletTxGroups = transactions
            .GroupBy(tx => tx.WalletId)
            .ToDictionary(
                g => g.Key,
                g => (
                    Income: g.Where(x => x.Type == (int)WalletTransactionType.Income).Sum(x => x.Amount),
                    Expense: g.Where(x => x.Type == (int)WalletTransactionType.Expense).Sum(x => x.Amount),
                    Count: g.Count()));

        var walletItems = reportWallets.Select(w =>
        {
            var hasAgg = walletTxGroups.TryGetValue(w.Id, out var agg);
            var inc = hasAgg ? agg.Income : 0m;
            var exp = hasAgg ? agg.Expense : 0m;
            return new WalletReportItem
            {
                Id = w.Id,
                Name = w.Name,
                Type = w.Type,
                Currency = w.Currency,
                InitialBalance = w.InitialBalance,
                CurrentBalance = w.CurrentBalance,
                MonthlyBudget = w.MonthlyBudget,
                IncomeInPeriod = inc,
                ExpenseInPeriod = exp,
                NetInPeriod = inc - exp,
                TransactionCount = hasAgg ? agg.Count : 0,
                IsOverBudget = w.MonthlyBudget is > 0 && exp > w.MonthlyBudget.Value,
                IsNegative = w.CurrentBalance < 0m
            };
        }).ToList();

        var primaryCurrency = walletItems
            .GroupBy(w => w.Currency)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .FirstOrDefault() ?? "VND";

        var currencyTotals = walletItems
            .GroupBy(w => w.Currency)
            .Select(g => new WalletCurrencySummary
            {
                Currency = g.Key,
                WalletCount = g.Count(),
                TotalBalance = g.Sum(x => x.CurrentBalance),
                TotalIncome = g.Sum(x => x.IncomeInPeriod),
                TotalExpense = g.Sum(x => x.ExpenseInPeriod)
            })
            .ToList();

        var section = new WalletsReportSection
        {
            TotalWallets = walletItems.Count,
            PrimaryCurrency = primaryCurrency,
            TotalBalancePrimaryCurrency = walletItems.Where(w => w.Currency == primaryCurrency).Sum(w => w.CurrentBalance),
            OverBudgetOrNegativeCount = walletItems.Count(w => w.IsNegative || w.IsOverBudget),
            TotalIncomeInPeriod = walletItems.Where(w => w.Currency == primaryCurrency).Sum(w => w.IncomeInPeriod),
            TotalExpenseInPeriod = walletItems.Where(w => w.Currency == primaryCurrency).Sum(w => w.ExpenseInPeriod),
            CurrencyTotals = currencyTotals,
            BarSeries = walletItems.Take(10).Select(w => new ReportBarBucket(
                w.Id.ToString(),
                w.Name,
                w.CurrentBalance,
                w.ExpenseInPeriod,
                w.IncomeInPeriod)).ToList(),
            PieSlices = walletItems.Take(8).Select((w, idx) => new ReportPieSlice(
                w.Id.ToString(),
                w.Name,
                w.CurrentBalance,
                w.IsNegative || w.IsOverBudget
                    ? "danger"
                    : idx % 3 == 0 ? "accent" : idx % 3 == 1 ? "white" : "lime-soft")).ToList(),
            Items = walletItems
        };

        return (section, primaryCurrency);
    }

    private static List<T>[] GroupIntoBuckets<T>(
        List<T> rows,
        List<TimeBucket> buckets,
        Func<T, DateTime> localDateSelector)
    {
        var grouped = new List<T>[buckets.Count];
        for (var i = 0; i < buckets.Count; i++)
            grouped[i] = [];

        foreach (var row in rows)
        {
            var date = localDateSelector(row);
            for (var i = 0; i < buckets.Count; i++)
            {
                if (date >= buckets[i].StartLocal && date <= buckets[i].EndLocal)
                    grouped[i].Add(row);
            }
        }

        return grouped;
    }

    private static NotesReportSection BuildNotesSection(
        List<NoteRow> rows,
        List<TimeBucket> buckets,
        TimeSpan localOffset)
    {
        var grouped = GroupIntoBuckets(rows, buckets, r => r.UpdatedAt.Add(localOffset).Date);
        var barSeries = buckets.Select((b, idx) =>
        {
            var inBucket = grouped[idx];
            var expired = inBucket.Count(r => r.IsExpired);
            var active = inBucket.Count - expired;
            return new ReportBarBucket(b.Key, b.Label, active, expired, 0m);
        }).ToList();

        var pinned = rows.Count(r => r.IsPinned);
        var shared = rows.Count(r => r.IsShared);
        var expiredCount = rows.Count(r => r.IsExpired);
        var activeCount = Math.Max(0, rows.Count - expiredCount);
        var ownedActiveUnpinned = Math.Max(0, rows.Count(r => !r.IsExpired && !r.IsPinned && !r.IsShared));

        var pieSlices = new List<ReportPieSlice>();
        if (ownedActiveUnpinned > 0) pieSlices.Add(new("active", "Đang hoạt động", ownedActiveUnpinned, "accent"));
        if (pinned > 0) pieSlices.Add(new("pinned", "Đã ghim", pinned, "white"));
        if (shared > 0) pieSlices.Add(new("shared", "Được chia sẻ", shared, "lime-soft"));
        if (expiredCount > 0) pieSlices.Add(new("expired", "Đã hết hạn", expiredCount, "danger"));

        return new NotesReportSection
        {
            TotalInPeriod = rows.Count,
            PinnedCount = pinned,
            SharedWithMeCount = shared,
            ExpiredCount = expiredCount,
            ActiveCount = activeCount,
            BarSeries = barSeries,
            PieSlices = pieSlices,
            Items = rows.Take(500).Select(r => new NoteReportItem
            {
                Id = r.Id,
                Title = r.Title,
                IsPinned = r.IsPinned,
                IsShared = r.IsShared,
                IsExpired = r.IsExpired,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
                ExpiresAt = r.ExpiresAt,
                TodoCount = r.TodoCount
            }).ToList()
        };
    }

    private static TodosReportSection BuildTodosSection(
        List<TodoRow> rows,
        List<TimeBucket> buckets,
        TimeSpan localOffset)
    {
        var grouped = GroupIntoBuckets(rows, buckets, r => (r.DueDate ?? r.CreatedAt).Add(localOffset).Date);
        var barSeries = buckets.Select((b, idx) =>
        {
            var inBucket = grouped[idx];
            var completed = inBucket.Count(r => r.IsCompleted);
            var overdue = inBucket.Count(r => r.IsOverdue);
            var pending = inBucket.Count(r => !r.IsCompleted && !r.IsOverdue);
            return new ReportBarBucket(b.Key, b.Label, completed, pending, overdue);
        }).ToList();

        var completedCount = rows.Count(r => r.IsCompleted);
        var overdueCount = rows.Count(r => r.IsOverdue);
        var pendingCount = rows.Count(r => !r.IsCompleted && !r.IsOverdue);
        var urgentCount = rows.Count(r => r.Priority == (int)TodoPriority.Urgent);
        var completionRate = rows.Count == 0 ? 0m : Math.Round(completedCount * 100m / rows.Count, 1);

        var pieSlices = new List<ReportPieSlice>();
        if (completedCount > 0) pieSlices.Add(new("completed", "Hoàn thành", completedCount, "accent"));
        if (pendingCount > 0) pieSlices.Add(new("pending", "Đang làm", pendingCount, "white"));
        if (overdueCount > 0) pieSlices.Add(new("overdue", "Quá hạn", overdueCount, "danger"));

        var prioritySlices = new List<ReportPieSlice>();
        var p4 = rows.Count(r => r.Priority == (int)TodoPriority.Urgent);
        var p3 = rows.Count(r => r.Priority == (int)TodoPriority.High);
        var p2 = rows.Count(r => r.Priority == (int)TodoPriority.Medium);
        var p1 = rows.Count(r => r.Priority == (int)TodoPriority.Low);
        if (p4 > 0) prioritySlices.Add(new("urgent", "Khẩn cấp", p4, "danger"));
        if (p3 > 0) prioritySlices.Add(new("high", "Cao", p3, "lime-soft"));
        if (p2 > 0) prioritySlices.Add(new("medium", "Trung bình", p2, "accent"));
        if (p1 > 0) prioritySlices.Add(new("low", "Thấp", p1, "muted"));

        return new TodosReportSection
        {
            TotalInPeriod = rows.Count,
            CompletedCount = completedCount,
            PendingCount = pendingCount + overdueCount,
            OverdueCount = overdueCount,
            UrgentCount = urgentCount,
            CompletionRate = completionRate,
            BarSeries = barSeries,
            PieSlices = pieSlices,
            PrioritySlices = prioritySlices,
            Items = rows.Take(500).Select(r => new TodoReportItem
            {
                Id = r.Id,
                NoteId = r.NoteId,
                NoteTitle = r.NoteTitle,
                Title = r.Title,
                IsCompleted = r.IsCompleted,
                IsOverdue = r.IsOverdue,
                Priority = r.Priority,
                DueDate = r.DueDate,
                CreatedAt = r.CreatedAt,
                CompletedAt = r.CompletedAt
            }).ToList()
        };
    }

    private static TransactionsReportSection BuildTransactionsSection(
        List<TransactionReportItem> rows,
        string fallbackCurrency,
        List<TimeBucket> buckets,
        TimeSpan localOffset)
    {
        var grouped = GroupIntoBuckets(rows, buckets, r => r.TransactionDate.Add(localOffset).Date);
        var barSeries = buckets.Select((b, idx) =>
        {
            var inBucket = grouped[idx];
            var income = inBucket.Where(r => r.Type == (int)WalletTransactionType.Income).Sum(r => r.Amount);
            var expense = inBucket.Where(r => r.Type == (int)WalletTransactionType.Expense).Sum(r => r.Amount);
            return new ReportBarBucket(b.Key, b.Label, income, expense, 0m);
        }).ToList();

        var totalIncome = rows.Where(r => r.Type == (int)WalletTransactionType.Income).Sum(r => r.Amount);
        var expenseRows = rows.Where(r => r.Type == (int)WalletTransactionType.Expense).ToList();
        var totalExpense = expenseRows.Sum(r => r.Amount);
        var avgExpense = expenseRows.Count == 0 ? 0m : Math.Round(totalExpense / expenseRows.Count, 2);

        var pieSlices = new List<ReportPieSlice>();
        if (totalIncome > 0) pieSlices.Add(new("income", "Thu nhập", totalIncome, "accent"));
        if (totalExpense > 0) pieSlices.Add(new("expense", "Chi phí", totalExpense, "danger"));

        var displayCurrency = rows.Select(r => r.Currency).FirstOrDefault() ?? fallbackCurrency;

        return new TransactionsReportSection
        {
            TotalCount = rows.Count,
            Currency = displayCurrency,
            TotalIncome = totalIncome,
            TotalExpense = totalExpense,
            NetChange = totalIncome - totalExpense,
            AverageExpense = avgExpense,
            BarSeries = barSeries,
            PieSlices = pieSlices,
            Items = rows.Take(500).ToList()
        };
    }

    private static string NormalizePeriod(string? raw)
    {
        return (raw ?? "month").Trim().ToLowerInvariant() switch
        {
            "week" => "week",
            "year" => "year",
            "custom" => "custom",
            _ => "month"
        };
    }

    private static (DateTime FromLocal, DateTime ToLocal) ResolveLocalDateRange(
        string period,
        DateTime? fromDate,
        DateTime? toDate,
        TimeSpan localOffset,
        DateTime nowLocal)
    {
        if (fromDate.HasValue && toDate.HasValue)
        {
            var f = fromDate.Value.Kind == DateTimeKind.Utc ? fromDate.Value.Add(localOffset).Date : fromDate.Value.Date;
            var t = toDate.Value.Kind == DateTimeKind.Utc ? toDate.Value.Add(localOffset).Date : toDate.Value.Date;
            return f <= t ? (f, t) : (t, f);
        }

        if (period == "week")
        {
            var diff = ((int)nowLocal.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var monday = nowLocal.Date.AddDays(-diff);
            return (monday, monday.AddDays(6));
        }

        if (period == "year")
        {
            var jan1 = new DateTime(nowLocal.Year, 1, 1);
            return (jan1, new DateTime(nowLocal.Year, 12, 31));
        }

        var first = new DateTime(nowLocal.Year, nowLocal.Month, 1);
        return (first, first.AddMonths(1).AddDays(-1));
    }

    private static (string Unit, List<TimeBucket> Buckets) BuildTimeBuckets(
        string period,
        DateTime fromLocal,
        DateTime toLocal)
    {
        var buckets = new List<TimeBucket>();
        var totalDays = (toLocal.Date - fromLocal.Date).Days + 1;

        if (period == "week" || (period == "custom" && totalDays <= 16))
        {
            var dayNames = new[] { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };
            for (var d = fromLocal.Date; d <= toLocal.Date; d = d.AddDays(1))
            {
                var label = period == "week"
                    ? $"{dayNames[(int)d.DayOfWeek]} {d:dd/MM}"
                    : d.ToString("dd/MM", CultureInfo.InvariantCulture);
                buckets.Add(new TimeBucket(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), label, d, d));
            }
            return ("day", buckets);
        }

        if (period == "month" || (period == "custom" && totalDays <= 95))
        {
            var cursor = fromLocal.Date;
            var idx = 1;
            while (cursor <= toLocal.Date)
            {
                var end = cursor.AddDays(6);
                if (end > toLocal.Date) end = toLocal.Date;
                var label = period == "month"
                    ? $"Tuần {idx} ({cursor:dd}/{cursor:MM})"
                    : $"{cursor:dd/MM}-{end:dd/MM}";
                buckets.Add(new TimeBucket($"w{idx}", label, cursor, end));
                cursor = end.AddDays(1);
                idx++;
            }
            return ("week", buckets);
        }

        var monthCursor = new DateTime(fromLocal.Year, fromLocal.Month, 1);
        var endMonth = new DateTime(toLocal.Year, toLocal.Month, 1);
        while (monthCursor <= endMonth)
        {
            var mStart = monthCursor < fromLocal.Date ? fromLocal.Date : monthCursor;
            var mLast = monthCursor.AddMonths(1).AddDays(-1);
            var mEnd = mLast > toLocal.Date ? toLocal.Date : mLast;
            var label = $"T{monthCursor.Month}" + (fromLocal.Year != toLocal.Year ? $"/{monthCursor:yy}" : string.Empty);
            buckets.Add(new TimeBucket(monthCursor.ToString("yyyy-MM", CultureInfo.InvariantCulture), label, mStart, mEnd));
            monthCursor = monthCursor.AddMonths(1);
        }
        return ("month", buckets);
    }

    private sealed record TimeBucket(string Key, string Label, DateTime StartLocal, DateTime EndLocal);

    private sealed record NoteRow(
        Guid Id,
        string Title,
        bool IsShared,
        bool IsPinned,
        bool IsExpired,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        DateTime? ExpiresAt,
        int TodoCount);

    private sealed record TodoRow(
        Guid Id,
        Guid NoteId,
        string NoteTitle,
        string Title,
        bool IsCompleted,
        bool IsOverdue,
        int Priority,
        DateTime? DueDate,
        DateTime CreatedAt,
        DateTime? CompletedAt);

    private sealed record WalletRow(
        Guid Id,
        string Name,
        string Type,
        string Currency,
        decimal InitialBalance,
        decimal CurrentBalance,
        decimal? MonthlyBudget);

    private sealed record TransactionAggRow(Guid WalletId, int Type, decimal Amount);
}

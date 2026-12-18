namespace SharedNote.Application.DTOs.Reports;

public sealed class OverviewReportQuery
{
    public string Period { get; init; } = "month";
    public DateTime? FromDate { get; init; }
    public DateTime? ToDate { get; init; }
    public Guid? WalletId { get; init; }
    public int TzOffsetMinutes { get; init; } = -420;
}

public sealed record ReportBarBucket(
    string Key,
    string Label,
    decimal Primary,
    decimal Secondary,
    decimal Tertiary);

public sealed record ReportPieSlice(
    string Key,
    string Label,
    decimal Value,
    string Tone);

public sealed class NoteReportItem
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public bool IsPinned { get; init; }
    public bool IsShared { get; init; }
    public bool IsExpired { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public int TodoCount { get; init; }
}

public sealed class NotesReportSection
{
    public int TotalInPeriod { get; init; }
    public int PinnedCount { get; init; }
    public int SharedWithMeCount { get; init; }
    public int ExpiredCount { get; init; }
    public int ActiveCount { get; init; }
    public List<ReportBarBucket> BarSeries { get; init; } = [];
    public List<ReportPieSlice> PieSlices { get; init; } = [];
    public List<NoteReportItem> Items { get; init; } = [];
}

public sealed class TodoReportItem
{
    public Guid Id { get; init; }
    public Guid NoteId { get; init; }
    public string NoteTitle { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public bool IsCompleted { get; init; }
    public bool IsOverdue { get; init; }
    public int Priority { get; init; }
    public DateTime? DueDate { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
}

public sealed class TodosReportSection
{
    public int TotalInPeriod { get; init; }
    public int CompletedCount { get; init; }
    public int PendingCount { get; init; }
    public int OverdueCount { get; init; }
    public int UrgentCount { get; init; }
    public decimal CompletionRate { get; init; }
    public List<ReportBarBucket> BarSeries { get; init; } = [];
    public List<ReportPieSlice> PieSlices { get; init; } = [];
    public List<ReportPieSlice> PrioritySlices { get; init; } = [];
    public List<TodoReportItem> Items { get; init; } = [];
}

public sealed class WalletCurrencySummary
{
    public string Currency { get; init; } = "VND";
    public int WalletCount { get; init; }
    public decimal TotalBalance { get; init; }
    public decimal TotalIncome { get; init; }
    public decimal TotalExpense { get; init; }
}

public sealed class WalletReportItem
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string Currency { get; init; } = "VND";
    public decimal InitialBalance { get; init; }
    public decimal CurrentBalance { get; init; }
    public decimal? MonthlyBudget { get; init; }
    public decimal IncomeInPeriod { get; init; }
    public decimal ExpenseInPeriod { get; init; }
    public decimal NetInPeriod { get; init; }
    public int TransactionCount { get; init; }
    public bool IsOverBudget { get; init; }
    public bool IsNegative { get; init; }
}

public sealed class WalletsReportSection
{
    public int TotalWallets { get; init; }
    public string PrimaryCurrency { get; init; } = "VND";
    public decimal TotalBalancePrimaryCurrency { get; init; }
    public int OverBudgetOrNegativeCount { get; init; }
    public decimal TotalExpenseInPeriod { get; init; }
    public decimal TotalIncomeInPeriod { get; init; }
    public List<WalletCurrencySummary> CurrencyTotals { get; init; } = [];
    public List<ReportBarBucket> BarSeries { get; init; } = [];
    public List<ReportPieSlice> PieSlices { get; init; } = [];
    public List<WalletReportItem> Items { get; init; } = [];
}

public sealed class TransactionReportItem
{
    public Guid Id { get; init; }
    public Guid WalletId { get; init; }
    public string WalletName { get; init; } = string.Empty;
    public string Currency { get; init; } = "VND";
    public int Type { get; init; }
    public decimal Amount { get; init; }
    public string Description { get; init; } = string.Empty;
    public DateTime TransactionDate { get; init; }
}

public sealed class TransactionsReportSection
{
    public int TotalCount { get; init; }
    public string Currency { get; init; } = "VND";
    public decimal TotalIncome { get; init; }
    public decimal TotalExpense { get; init; }
    public decimal NetChange { get; init; }
    public decimal AverageExpense { get; init; }
    public List<ReportBarBucket> BarSeries { get; init; } = [];
    public List<ReportPieSlice> PieSlices { get; init; } = [];
    public List<TransactionReportItem> Items { get; init; } = [];
}

public sealed class OverviewReportResponse
{
    public string Period { get; init; } = "month";
    public DateTime FromDateUtc { get; init; }
    public DateTime ToDateUtc { get; init; }
    public string BucketUnit { get; init; } = "week";
    public NotesReportSection Notes { get; init; } = new();
    public TodosReportSection Todos { get; init; } = new();
    public WalletsReportSection Wallets { get; init; } = new();
    public TransactionsReportSection Transactions { get; init; } = new();
}

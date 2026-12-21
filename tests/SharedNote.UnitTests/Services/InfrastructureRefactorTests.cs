using System.Collections;
using System.Reflection;
using SharedNote.Application.DTOs.Reports;
using SharedNote.Domain.Enums;
using SharedNote.Infrastructure.Services;

namespace SharedNote.UnitTests.Services;

public sealed class InfrastructureRefactorTests
{
    private static readonly Type ReportServiceType = typeof(ReportService);
    private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

    [Fact]
    public void ReportService_BuildWalletsSection_AggregatesMultiCurrencyAndFlagsWarnings()
    {
        var walletRowType = ReportServiceType.GetNestedType("WalletRow", BindingFlags.NonPublic)!;
        var txAggRowType = ReportServiceType.GetNestedType("TransactionAggRow", BindingFlags.NonPublic)!;

        var w1Id = Guid.NewGuid();
        var w2Id = Guid.NewGuid();

        var wallets = CreateTypedList(walletRowType,
            Activator.CreateInstance(walletRowType, w1Id, "Cash VND", "Cash", "VND", 100m, 50m, 40m)!,
            Activator.CreateInstance(walletRowType, w2Id, "Debt VND", "Personal", "VND", 0m, -20m, null)!);

        var txs = CreateTypedList(txAggRowType,
            Activator.CreateInstance(txAggRowType, w1Id, (int)WalletTransactionType.Income, 100m)!,
            Activator.CreateInstance(txAggRowType, w1Id, (int)WalletTransactionType.Expense, 50m)!,
            Activator.CreateInstance(txAggRowType, w2Id, (int)WalletTransactionType.Expense, 20m)!);

        var method = ReportServiceType.GetMethod("BuildWalletsSection", PrivateStatic)!;
        var rawResult = method.Invoke(null, [wallets, txs])!;
        var tuple = ((WalletsReportSection Section, string PrimaryCurrency))rawResult;

        Assert.Equal("VND", tuple.PrimaryCurrency);
        Assert.Equal(2, tuple.Section.TotalWallets);
        Assert.Equal(30m, tuple.Section.TotalBalancePrimaryCurrency);
        Assert.Equal(2, tuple.Section.OverBudgetOrNegativeCount);
        Assert.Equal(100m, tuple.Section.TotalIncomeInPeriod);
        Assert.Equal(70m, tuple.Section.TotalExpenseInPeriod);
        Assert.True(tuple.Section.Items[0].IsOverBudget);
        Assert.True(tuple.Section.Items[1].IsNegative);
        Assert.Equal("danger", tuple.Section.PieSlices[0].Tone);
        Assert.Equal("danger", tuple.Section.PieSlices[1].Tone);
    }

    [Fact]
    public void ReportService_BuildNotesTodosAndTransactionsSections_BucketAndAggregateAccurately()
    {
        var bucketType = ReportServiceType.GetNestedType("TimeBucket", BindingFlags.NonPublic)!;
        var noteRowType = ReportServiceType.GetNestedType("NoteRow", BindingFlags.NonPublic)!;
        var todoRowType = ReportServiceType.GetNestedType("TodoRow", BindingFlags.NonPublic)!;

        var d1 = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var d2 = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Unspecified);
        var offset = TimeSpan.FromHours(7);

        var buckets = CreateTypedList(bucketType,
            Activator.CreateInstance(bucketType, "b1", "Day 1", d1, d1)!,
            Activator.CreateInstance(bucketType, "b2", "Day 2", d2, d2)!);

        var noteUtc1 = new DateTime(2026, 11, 30, 18, 0, 0, DateTimeKind.Utc); // 2026-12-01 01:00 local
        var noteUtc2 = new DateTime(2026, 12, 2, 1, 0, 0, DateTimeKind.Utc);   // 2026-12-02 08:00 local
        var notes = CreateTypedList(noteRowType,
            Activator.CreateInstance(noteRowType, Guid.NewGuid(), "N1", false, true, false, noteUtc1, noteUtc1, null, 2)!,
            Activator.CreateInstance(noteRowType, Guid.NewGuid(), "N2", true, false, true, noteUtc2, noteUtc2, noteUtc2, 0)!);

        var notesSection = (NotesReportSection)ReportServiceType.GetMethod("BuildNotesSection", PrivateStatic)!
            .Invoke(null, [notes, buckets, offset])!;
        Assert.Equal(2, notesSection.TotalInPeriod);
        Assert.Equal(1, notesSection.ActiveCount);
        Assert.Equal(1, notesSection.ExpiredCount);
        Assert.Equal(1m, notesSection.BarSeries[0].Primary);
        Assert.Equal(1m, notesSection.BarSeries[1].Secondary);

        var todos = CreateTypedList(todoRowType,
            Activator.CreateInstance(todoRowType, Guid.NewGuid(), Guid.NewGuid(), "N1", "Done", true, false, (int)TodoPriority.Urgent, noteUtc1, noteUtc1, noteUtc1)!,
            Activator.CreateInstance(todoRowType, Guid.NewGuid(), Guid.NewGuid(), "N1", "Late", false, true, (int)TodoPriority.High, noteUtc2, noteUtc2, null)!,
            Activator.CreateInstance(todoRowType, Guid.NewGuid(), Guid.NewGuid(), "N1", "Open", false, false, (int)TodoPriority.Low, noteUtc2, noteUtc2, null)!);

        var todosSection = (TodosReportSection)ReportServiceType.GetMethod("BuildTodosSection", PrivateStatic)!
            .Invoke(null, [todos, buckets, offset])!;
        Assert.Equal(3, todosSection.TotalInPeriod);
        Assert.Equal(1, todosSection.CompletedCount);
        Assert.Equal(2, todosSection.PendingCount); // pending + overdue preserved
        Assert.Equal(1, todosSection.OverdueCount);
        Assert.Equal(1, todosSection.UrgentCount);
        Assert.Equal(33.3m, todosSection.CompletionRate);
        Assert.Equal(1m, todosSection.BarSeries[0].Primary);
        Assert.Equal(1m, todosSection.BarSeries[1].Secondary);
        Assert.Equal(1m, todosSection.BarSeries[1].Tertiary);
        Assert.Equal(3, todosSection.PrioritySlices.Count);

        var txItems = new List<TransactionReportItem>
        {
            new() { Id = Guid.NewGuid(), WalletId = Guid.NewGuid(), WalletName = "W", Currency = "VND", Type = (int)WalletTransactionType.Income, Amount = 200m, Description = "In", TransactionDate = noteUtc1 },
            new() { Id = Guid.NewGuid(), WalletId = Guid.NewGuid(), WalletName = "W", Currency = "VND", Type = (int)WalletTransactionType.Expense, Amount = 50m, Description = "Out", TransactionDate = noteUtc2 }
        };

        var txSection = (TransactionsReportSection)ReportServiceType.GetMethod("BuildTransactionsSection", PrivateStatic)!
            .Invoke(null, [txItems, "VND", buckets, offset])!;
        Assert.Equal(200m, txSection.TotalIncome);
        Assert.Equal(50m, txSection.TotalExpense);
        Assert.Equal(150m, txSection.NetChange);
        Assert.Equal(200m, txSection.BarSeries[0].Primary);
        Assert.Equal(50m, txSection.BarSeries[1].Secondary);
    }

    private static IList CreateTypedList(Type elementType, params object[] items)
    {
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType))!;
        foreach (var item in items)
            list.Add(item);
        return list;
    }
}

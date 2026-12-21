using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SharedNote.Infrastructure.Data;

namespace SharedNote.Infrastructure.Services;

public sealed class TodoReminderHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TodoReminderHostedService> _logger;
    private readonly HashSet<string> _sent = new(StringComparer.Ordinal);
    private static readonly TimeZoneInfo VietnamTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "SE Asia Standard Time" : "Asia/Ho_Chi_Minh");

    public TodoReminderHostedService(IServiceScopeFactory scopeFactory, ILogger<TodoReminderHostedService> logger)
    { _scopeFactory = scopeFactory; _logger = logger; }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await CheckAsync(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken)) await CheckAsync(stoppingToken);
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var sender = scope.ServiceProvider.GetRequiredService<SharedNote.Application.Interfaces.IEmailSender>();
            var now = DateTime.UtcNow;
            var until = now.AddMinutes(10);
            var todos = await db.Todos.AsNoTracking().Include(x => x.Note).Where(x => !x.IsCompleted && x.DueDate.HasValue && x.DueDate > now && x.DueDate <= until).ToListAsync(cancellationToken);
            foreach (var todo in todos)
            {
                var todoDueLocal = ToVietnamLocalTime(todo.DueDate!.Value);
                await TrySendReminderAsync(
                    db,
                    sender,
                    $"{todo.Id}:{todo.DueDate:O}",
                    todo.NoteId,
                    todo.Note.OwnerId,
                    $"Nhắc việc: {todo.Title}",
                    $"<p>Công việc <strong>{todo.Title}</strong> của ghi chú <strong>{todo.Note.Title}</strong> sẽ đến hạn lúc {todoDueLocal:dd/MM/yyyy HH:mm}.</p>",
                    cancellationToken);
            }

            var notes = await db.Notes
                .AsNoTracking()
                .Include(x => x.Todos)
                .Where(x => x.DeletedAt == null &&
                    (x.ExpiresAt.HasValue || x.Todos.Any(todo =>
                        !todo.IsCompleted && todo.DueDate.HasValue && todo.DueDate > now)))
                .ToListAsync(cancellationToken);

            foreach (var note in notes)
            {
                // Ưu tiên hạn của ghi chú. Chỉ dùng hạn todo muộn nhất
                // khi ghi chú không có hạn riêng.
                var latestTodoDue = note.Todos
                    .Where(todo => !todo.IsCompleted && todo.DueDate.HasValue)
                    .Select(todo => todo.DueDate!.Value)
                    .DefaultIfEmpty()
                    .Max();
                var reminderAt = note.ExpiresAt ??
                    (latestTodoDue == default ? (DateTime?)null : latestTodoDue);

                if (!reminderAt.HasValue || reminderAt.Value <= now || reminderAt.Value > until)
                    continue;

                var todoDue = note.Todos
                    .Where(todo => !todo.IsCompleted && todo.DueDate.HasValue)
                    .OrderByDescending(todo => todo.DueDate)
                    .FirstOrDefault();
                var reminderLocal = ToVietnamLocalTime(reminderAt.Value);
                var reason = note.ExpiresAt.HasValue
                    ? $"Ghi chú sẽ hết hạn lúc <strong>{reminderLocal:dd/MM/yyyy HH:mm}</strong>."
                    : $"Công việc <strong>{todoDue!.Title}</strong> trong ghi chú này sẽ đến hạn lúc {reminderLocal:dd/MM/yyyy HH:mm}.";

                await TrySendReminderAsync(
                    db,
                    sender,
                    $"note:{note.Id}:{reminderAt.Value:O}",
                    note.Id,
                    note.OwnerId,
                    $"Nhắc hạn ghi chú: {note.Title}",
                    $"<p>Nhắc bạn về ghi chú <strong>{note.Title}</strong>.</p><p>{reason}</p>",
                    cancellationToken);
            }

            var recurringNotes = await db.Notes
                .Where(x => x.DeletedAt == null && x.HasRecurringReminder &&
                            x.RecurrenceAt.HasValue && x.RecurrenceAt > now && x.RecurrenceAt <= until)
                .ToListAsync(cancellationToken);

            foreach (var note in recurringNotes)
            {
                var sent = await TrySendReminderAsync(
                    db,
                    sender,
                    $"recurring:{note.Id}:{note.RecurrenceAt!.Value:O}",
                    note.Id,
                    note.OwnerId,
                    $"Nhắc định kỳ: {note.Title}",
                    $"<p>Đến lịch nhắc định kỳ cho ghi chú <strong>{note.Title}</strong>.</p>",
                    cancellationToken);

                if (sent)
                    note.ScheduleNextReminder();
            }

            if (recurringNotes.Count > 0)
                await db.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception) { _logger.LogError(exception, "Không thể gửi email nhắc Todo."); }
    }

    private async Task<bool> TrySendReminderAsync(
        AppDbContext db,
        SharedNote.Application.Interfaces.IEmailSender sender,
        string dedupKey,
        Guid noteId,
        Guid ownerId,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        if (_sent.Contains(dedupKey))
            return false;

        var recipients = await GetRecipientsAsync(db, noteId, ownerId, cancellationToken);
        foreach (var recipient in recipients)
            await sender.SendAsync(recipient, subject, htmlBody, cancellationToken);

        if (recipients.Count == 0)
            return false;

        _sent.Add(dedupKey);
        return true;
    }

    private static DateTime ToVietnamLocalTime(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), VietnamTimeZone);

    private static async Task<List<string>> GetRecipientsAsync(
        AppDbContext db,
        Guid noteId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var recipients = await db.NoteShares
            .AsNoTracking()
            .Where(x => x.NoteId == noteId)
            .Join(db.Users, share => share.UserId, user => user.Id, (_, user) => user.Email)
            .ToListAsync(cancellationToken);

        var ownerEmail = await db.Users
            .Where(x => x.Id == ownerId)
            .Select(x => x.Email)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(ownerEmail))
            recipients.Add(ownerEmail);

        return recipients
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}

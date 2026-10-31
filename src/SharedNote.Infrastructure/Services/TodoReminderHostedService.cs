using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SharedNote.Infrastructure.Data;
using SharedNote.Application.Services.Auth;
using SharedNote.Domain.Entities;

namespace SharedNote.Infrastructure.Services;

public sealed class TodoReminderHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TodoReminderHostedService> _logger;
    private readonly HashSet<string> _sent = new(StringComparer.Ordinal);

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
            var verification = scope.ServiceProvider.GetRequiredService<IEmailVerificationService>();
            var now = DateTime.UtcNow;
            var until = now.AddMinutes(10);
            var todos = await db.Todos.AsNoTracking().Include(x => x.Note).Where(x => !x.IsCompleted && x.DueDate.HasValue && x.DueDate > now && x.DueDate <= until).ToListAsync(cancellationToken);
            foreach (var todo in todos)
            {
                var key = $"{todo.Id}:{todo.DueDate:O}";
                if (_sent.Contains(key)) continue;
                var recipients = await GetRecipientsAsync(db, todo.NoteId, todo.Note.OwnerId, verification, cancellationToken);
                foreach (var recipient in recipients)
                    await sender.SendAsync(recipient, $"Nhắc việc: {todo.Title}", $"<p>Công việc <strong>{todo.Title}</strong> của ghi chú <strong>{todo.Note.Title}</strong> sẽ đến hạn lúc {todo.DueDate:dd/MM/yyyy HH:mm}.</p>", cancellationToken);
                _sent.Add(key);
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
                var reminderAt = new[]
                {
                    note.ExpiresAt,
                    note.Todos
                        .Where(todo => !todo.IsCompleted && todo.DueDate.HasValue)
                        .Select(todo => todo.DueDate)
                        .Max()
                }
                .Where(value => value.HasValue)
                .Select(value => value!.Value)
                .DefaultIfEmpty()
                .Max();

                if (reminderAt <= now || reminderAt > until)
                    continue;

                var key = $"note:{note.Id}:{reminderAt:O}";
                if (_sent.Contains(key))
                    continue;

                var recipients = await GetRecipientsAsync(db, note.Id, note.OwnerId, verification, cancellationToken);
                var todoDue = note.Todos
                    .Where(todo => !todo.IsCompleted && todo.DueDate.HasValue)
                    .OrderByDescending(todo => todo.DueDate)
                    .FirstOrDefault();
                var reason = todoDue is not null && todoDue.DueDate == reminderAt
                    ? $"Công việc <strong>{todoDue.Title}</strong> trong ghi chú này sẽ đến hạn lúc {reminderAt:dd/MM/yyyy HH:mm}."
                    : $"Ghi chú sẽ hết hạn lúc <strong>{reminderAt:dd/MM/yyyy HH:mm}</strong>.";

                foreach (var recipient in recipients)
                    await sender.SendAsync(recipient, $"Nhắc hạn ghi chú: {note.Title}", $"<p>Nhắc bạn về ghi chú <strong>{note.Title}</strong>.</p><p>{reason}</p>", cancellationToken);

                _sent.Add(key);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception) { _logger.LogError(exception, "Không thể gửi email nhắc Todo."); }
    }

    private static async Task<List<string>> GetRecipientsAsync(
        AppDbContext db,
        Guid noteId,
        Guid ownerId,
        IEmailVerificationService verification,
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
            .Where(verification.IsVerifiedEmail)
            .ToList();
    }
}

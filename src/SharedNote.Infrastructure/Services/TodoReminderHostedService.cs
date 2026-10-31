using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SharedNote.Infrastructure.Data;
using SharedNote.Application.Services.Auth;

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
                var recipients = await db.NoteShares.AsNoTracking().Where(x => x.NoteId == todo.NoteId).Join(db.Users, share => share.UserId, user => user.Id, (_, user) => user.Email).ToListAsync(cancellationToken);
                var ownerEmail = await db.Users.Where(x => x.Id == todo.Note.OwnerId).Select(x => x.Email).FirstOrDefaultAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(ownerEmail)) recipients.Add(ownerEmail);
                foreach (var recipient in recipients.Distinct(StringComparer.OrdinalIgnoreCase).Where(verification.IsVerifiedEmail))
                    await sender.SendAsync(recipient, $"Nhắc việc: {todo.Title}", $"<p>Công việc <strong>{todo.Title}</strong> của ghi chú <strong>{todo.Note.Title}</strong> sẽ đến hạn lúc {todo.DueDate:dd/MM/yyyy HH:mm}.</p>", cancellationToken);
                _sent.Add(key);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception) { _logger.LogError(exception, "Không thể gửi email nhắc Todo."); }
    }
}

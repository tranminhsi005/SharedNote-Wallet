using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using SharedNote.Application.Interfaces.Auth;
using SharedNote.Application.Interfaces.Repositories;

using SharedNote.Infrastructure.Authentication;
using SharedNote.Infrastructure.Data;
using SharedNote.Infrastructure.Repositories;
using SharedNote.Infrastructure.Security;
using SharedNote.Infrastructure.Services;
using Microsoft.Extensions.Logging;
using SharedNote.Application.Interfaces;
using SharedNote.Application.Interfaces.Services;

namespace SharedNote.Infrastructure.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString(
                "DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' was not found.");

        services.AddDbContext<AppDbContext>(options =>
        {
            options
                .UseNpgsql(connectionString)
                .ConfigureWarnings(warnings =>
                    warnings.Ignore(RelationalEventId.PendingModelChangesWarning));
        });

        services.Configure<JwtSettings>(
            configuration.GetSection(
                JwtSettings.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();

        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IPasswordHasher, PasswordHasherService>();

        services.AddScoped<IRefreshTokenService, RefreshTokenService>();

        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IEmailSender>(serviceProvider =>
        {
            var client = new HttpClient
            {
                BaseAddress = new Uri("https://api.brevo.com/"),
                Timeout = TimeSpan.FromSeconds(15)
            };

            return new BrevoEmailSender(
                client,
                serviceProvider.GetRequiredService<IConfiguration>());
        });
        var geminiHttpClient = new HttpClient
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/"),
            Timeout = TimeSpan.FromSeconds(45)
        };

        services.AddSingleton<IVoiceDraftService>(serviceProvider =>
            new GeminiVoiceDraftService(
                geminiHttpClient,
                serviceProvider.GetRequiredService<IConfiguration>(),
                serviceProvider.GetRequiredService<ILogger<GeminiVoiceDraftService>>()));

        services.AddScoped<IShAgentDataService, ShAgentDataService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddSingleton<IShLiveSessionService, GeminiShLiveSessionService>();
        services.AddScoped<IShAgentService>(serviceProvider =>
            new GeminiShAgentService(
                geminiHttpClient,
                serviceProvider.GetRequiredService<IConfiguration>(),
                serviceProvider.GetRequiredService<IShAgentDataService>(),
                serviceProvider.GetRequiredService<ILogger<GeminiShAgentService>>()));
        services.AddHostedService<TodoReminderHostedService>();

        services.AddScoped<INoteRepository, NoteRepository>();

        services.AddScoped<ITodoRepository, TodoRepository>();

        services.AddScoped<INoteShareRepository, NoteShareRepository>();

        services.AddScoped<ICommentRepository, CommentRepository>();

        services.AddScoped<IAuditLogRepository, AuditLogRepository>();

        services.AddScoped<INotificationRepository, NotificationRepository>();

        services.AddScoped<IWalletRepository, WalletRepository>();

        services.AddScoped<IWalletMemberRepository, WalletMemberRepository>();

        services.AddScoped<IWalletTransactionRepository, WalletTransactionRepository>();

        services.AddScoped<IWalletTransferRepository, WalletTransferRepository>();

        services.AddScoped<IWalletStatisticsRepository, WalletStatisticsRepository>();

        services.AddScoped<IWalletAuditLogRepository, WalletAuditLogRepository>();

        return services;
    }
}


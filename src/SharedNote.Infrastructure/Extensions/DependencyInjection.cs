using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using SharedNote.Application.Interfaces.Auth;
using SharedNote.Application.Interfaces.Repositories;

using SharedNote.Infrastructure.Authentication;
using SharedNote.Infrastructure.Data;
using SharedNote.Infrastructure.Repositories;
using SharedNote.Infrastructure.Security;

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
            options.UseNpgsql(connectionString);
        });

        services.Configure<JwtSettings>(
            configuration.GetSection(
                JwtSettings.SectionName));

        services.AddScoped<
            IUserRepository,
            UserRepository>();

        services.AddScoped<
            IRefreshTokenRepository,
            RefreshTokenRepository>();

        services.AddScoped<
            IUnitOfWork,
            UnitOfWork>();

        services.AddScoped<
            IPasswordHasher,
            PasswordHasherService>();

        services.AddScoped<
            IRefreshTokenService,
            RefreshTokenService>();

        services.AddScoped<
            IJwtTokenService,
            JwtTokenService>();

        services.AddScoped<
            INoteRepository,
            NoteRepository>();

        services.AddScoped<
            ITodoRepository,
            TodoRepository>();

        services.AddScoped<
            INoteShareRepository,
            NoteShareRepository>();

        services.AddScoped<
            ICommentRepository,
            CommentRepository>();

        services.AddScoped<
            IAuditLogRepository,
            AuditLogRepository>();

        services.AddScoped<
            INotificationRepository,
            NotificationRepository>();

        return services;
    }
}
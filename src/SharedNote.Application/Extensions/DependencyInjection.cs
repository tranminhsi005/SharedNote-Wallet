using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SharedNote.Application.Authorization;
using SharedNote.Application.Authorization.Wallets;
using SharedNote.Application.Interfaces.Repositories;
using SharedNote.Application.Interfaces.Services;
using SharedNote.Application.Services.Audit;
using SharedNote.Application.Services.Auth;
using SharedNote.Application.Services.Comments;
using SharedNote.Application.Services.Notes;
using SharedNote.Application.Services.Notifications;
using SharedNote.Application.Services.Sharing;
using SharedNote.Application.Services.Todos;
using SharedNote.Application.Services.Users;
using SharedNote.Application.Services.Wallets;
using SharedNote.Application.Services.WalletsAuditLogs;

namespace SharedNote.Application.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<IEmailVerificationService, EmailVerificationService>();

        services.AddScoped<IUserService, UserService>();

        services.AddScoped<INoteService, NoteService>();

        services.AddScoped<ITodoService, TodoService>();

        services.AddScoped<INoteAccessService, NoteAccessService>();

        services.AddScoped<ISharingService, SharingService>();

        services.AddScoped<ICommentService, CommentService>();

        services.AddScoped<IAuditLogService, AuditLogService>();

        services.AddScoped<INotificationService, NotificationService>();
        
        services.AddScoped<INotificationWriter, NotificationWriter>();

        services.AddScoped<IWalletAccessService, WalletAccessService>();

        services.AddScoped<IWalletService, WalletService>();

        services.AddScoped<IWalletMemberService, WalletMemberService>();

        services.AddScoped<IWalletTransactionService, WalletTransactionService>();

        services.AddScoped<IWalletTransferService, WalletTransferService>();

        services.AddScoped<IWalletStatisticsService, WalletStatisticsService>();

        services.AddScoped<IWalletAuditLogService, WalletAuditLogService>();

        return services;
    }
}

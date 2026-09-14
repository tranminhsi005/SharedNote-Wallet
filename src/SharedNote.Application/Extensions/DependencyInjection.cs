using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SharedNote.Application.Services.Auth;
using SharedNote.Application.Services.Notes;
using SharedNote.Application.Services.Users;
using SharedNote.Application.Services.Todos;
using SharedNote.Application.Authorization;
using SharedNote.Application.Services.Sharing;

namespace SharedNote.Application.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();

        services.AddScoped<IUserService, UserService>();

        services.AddScoped<INoteService, NoteService>();

        services.AddScoped<ITodoService, TodoService>();

        services.AddScoped<INoteAccessService, NoteAccessService>();

        services.AddScoped<ISharingService, SharingService>();

        return services;
    }
}
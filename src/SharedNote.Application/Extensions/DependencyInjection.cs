using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SharedNote.Application.Services.Auth;
using SharedNote.Application.Services.Notes;
using SharedNote.Application.Services.Users;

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

        return services;
    }
}
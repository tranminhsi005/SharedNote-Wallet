using SharedNote.Application.Common.Exceptions;
using SharedNote.Application.Interfaces;

namespace SharedNote.Application.Common.Helpers;

internal static class CurrentUserExtensions
{
    public static Guid GetRequiredUserId(this ICurrentUserService currentUserService)
    {
        if (!currentUserService.IsAuthenticated)
            throw new UnauthorizedException("Authentication is required.");

        return currentUserService.UserId
            ?? throw new UnauthorizedException("Authentication is invalid.");
    }
}

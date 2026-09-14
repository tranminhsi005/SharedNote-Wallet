using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SharedNote.Application.Common.Exceptions;

namespace SharedNote.API.Middleware;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ValidationException validationException =>
            (
                StatusCodes.Status422UnprocessableEntity,
                "Validation error",
                string.Join(
                    " ",
                    validationException.Errors
                        .Select(x => x.ErrorMessage))
            ),

            UnauthorizedException =>
            (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                exception.Message
            ),

            ConflictException =>
            (
                StatusCodes.Status409Conflict,
                "Conflict",
                exception.Message
            ),

            NotFoundException =>
            (
                StatusCodes.Status404NotFound,
                "Not Found",
                exception.Message
            ),

            ForbiddenException =>
            (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                exception.Message
            ),

            _ =>
            (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred."
            )
        };

        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "Unhandled exception. TraceId: {TraceId}",
                httpContext.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning(
                "Handled exception {ExceptionType}: {Message}. TraceId: {TraceId}",
                exception.GetType().Name,
                exception.Message,
                httpContext.TraceIdentifier);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] =
            httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            cancellationToken);

        return true;
    }
}
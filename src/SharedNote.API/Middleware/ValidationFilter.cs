using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SharedNote.API.Middleware;

public sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType =
                typeof(IValidator<>).MakeGenericType(
                    argument.GetType());

            var validator =
                context.HttpContext.RequestServices
                    .GetService(validatorType);

            if (validator is not IValidator concreteValidator)
            {
                continue;
            }

            var validationContext =
                new ValidationContext<object>(argument);

            var result =
                await concreteValidator.ValidateAsync(
                    validationContext,
                    context.HttpContext.RequestAborted);

            if (result.IsValid)
            {
                continue;
            }

            var errors =
                result.Errors
                    .GroupBy(x => x.PropertyName)
                    .ToDictionary(
                        x => x.Key,
                        x => x.Select(e => e.ErrorMessage)
                            .ToArray());

            var problemDetails =
                new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Validation failed",
                    Detail = "One or more validation errors occurred.",
                    Instance = context.HttpContext.Request.Path
                };

            problemDetails.Extensions["traceId"] =
                context.HttpContext.TraceIdentifier;

            context.Result =
                new ObjectResult(problemDetails)
                {
                    StatusCode =
                        StatusCodes.Status422UnprocessableEntity
                };

            return;
        }

        await next();
    }
}
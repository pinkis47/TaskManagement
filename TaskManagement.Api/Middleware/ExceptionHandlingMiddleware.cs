using FluentValidation;
using TaskManagement.Application.DTOs;
using TaskManagement.Domain.Exceptions;

namespace TaskManagement.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted) throw;

            var (status, message, data) = exception switch
            {
                ValidationException validation => (StatusCodes.Status400BadRequest, "Validation failed.", (object?)new { errors = validation.Errors.GroupBy(x => x.PropertyName).ToDictionary(x => x.Key, x => x.Select(e => e.ErrorMessage).ToArray()) }),
                NotFoundException => (StatusCodes.Status404NotFound, exception.Message, null),
                ConflictException => (StatusCodes.Status409Conflict, exception.Message, null),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, exception.Message, null),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null)
            };

            if (status == StatusCodes.Status500InternalServerError) logger.LogError(exception, "Unhandled request error.");
            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new ApiResponse<object>(false, message, data));
        }
    }
}

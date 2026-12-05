using FamilyTree.API.Services;
using FamilyTree.Application.Authorization;
using FamilyTree.Application.Rules;
using FluentValidation;

namespace FamilyTree.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException validationException)
        {
            var message = $"Validation error: {string.Join("; ", validationException.Errors.Select(e => e.ErrorMessage))}";
            _logger.LogWarning(validationException, message);
            DebugFileLogger.Log($"WARN {context.Request.Method} {context.Request.Path} | {message}");
            await HandleExceptionAsync(context, StatusCodes.Status400BadRequest, "Validation failed", validationException.Errors.Select(e => e.ErrorMessage));
        }
        catch (PossibleDuplicatePersonException duplicateException)
        {
            _logger.LogWarning(duplicateException, "Possible duplicate person was blocked pending confirmation.");
            await HandleExceptionAsync(
                context,
                StatusCodes.Status409Conflict,
                duplicateException.Message,
                new { count = duplicateException.DuplicateCount });
        }
        catch (UnauthorizedAccessException unauthorizedAccessException)
        {
            var message = $"Unauthorized request: {unauthorizedAccessException.Message}";
            _logger.LogWarning(unauthorizedAccessException, message);
            DebugFileLogger.Log($"WARN {context.Request.Method} {context.Request.Path} | {message}");
            await HandleExceptionAsync(context, StatusCodes.Status401Unauthorized, unauthorizedAccessException.Message);
        }
        catch (AccessDeniedException accessDeniedException)
        {
            _logger.LogWarning(accessDeniedException, "Forbidden request: {Message}", accessDeniedException.Message);
            await HandleExceptionAsync(context, StatusCodes.Status403Forbidden, accessDeniedException.Message);
        }
        catch (KeyNotFoundException)
        {
            await HandleExceptionAsync(context, StatusCodes.Status404NotFound, "Not found");
        }
        catch (InvalidOperationException invalidOperationException)
        {
            var message = $"Invalid operation: {invalidOperationException.Message}";
            _logger.LogWarning(invalidOperationException, message);
            DebugFileLogger.Log($"WARN {context.Request.Method} {context.Request.Path} | {message}");
            await HandleExceptionAsync(context, StatusCodes.Status400BadRequest, invalidOperationException.Message);
        }
        catch (Exception ex)
        {
            var message = $"Unhandled exception: {ex.Message}";
            _logger.LogError(ex, message);
            DebugFileLogger.Log($"ERROR {context.Request.Method} {context.Request.Path} | {message}");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        return HandleExceptionAsync(context, StatusCodes.Status500InternalServerError, "An unexpected error occurred", exception.Message);
    }

    private static Task HandleExceptionAsync(HttpContext context, int statusCode, string message, object? details = null)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var response = new Dictionary<string, object?>
        {
            ["message"] = message
        };

        if (details != null)
        {
            response["details"] = details;
        }

        return context.Response.WriteAsJsonAsync(response);
    }
}

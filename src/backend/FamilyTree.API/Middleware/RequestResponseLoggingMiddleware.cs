using System.Text;
using FamilyTree.API.Services;

namespace FamilyTree.API.Middleware;

public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public RequestResponseLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requestPath = context.Request.Path.Value ?? string.Empty;
        var requestMethod = context.Request.Method;

        DebugFileLogger.Log($"REQUEST {requestMethod} {requestPath} | Query={DebugFileLogger.SafeValue(context.Request.QueryString.Value)}");

        context.Request.EnableBuffering();

        var requestBody = string.Empty;
        if (context.Request.Body.CanSeek)
        {
            context.Request.Body.Position = 0;
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            requestBody = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;
        }

        if (!string.IsNullOrWhiteSpace(requestBody))
        {
            DebugFileLogger.Log($"REQUEST BODY {requestMethod} {requestPath} | {DebugFileLogger.SafeValue(requestBody)}");
        }

        var originalBodyStream = context.Response.Body;
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        try
        {
            await _next(context);
        }
        finally
        {
            context.Response.Body = originalBodyStream;
            responseBody.Position = 0;
            var responseBodyContent = await new StreamReader(responseBody).ReadToEndAsync();

            DebugFileLogger.Log($"RESPONSE {requestMethod} {requestPath} | Status={context.Response.StatusCode} | {DebugFileLogger.SafeValue(responseBodyContent)}");

            responseBody.Position = 0;
            await responseBody.CopyToAsync(originalBodyStream);
        }
    }
}

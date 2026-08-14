using System.Net;
using System.Text.Json;
using ProjectManagement.Application.Exceptions;

namespace ProjectManagement.API.Middleware;

// Centralized mapping of application exceptions -> HTTP status codes + a consistent JSON error shape.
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
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        var (statusCode, title) = ex switch
        {
            NotFoundException => (HttpStatusCode.NotFound, "Not Found"),
            BusinessRuleException => (HttpStatusCode.BadRequest, "Business Rule Violation"),
            ValidationAppException => (HttpStatusCode.BadRequest, "Validation Failed"),
            UnauthorizedAppException => (HttpStatusCode.Unauthorized, "Unauthorized"),
            ConcurrencyConflictException => (HttpStatusCode.Conflict, "Concurrency Conflict"),
            _ => (HttpStatusCode.InternalServerError, "Server Error")
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(ex, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            _logger.LogWarning("{ExceptionType}: {Message}", ex.GetType().Name, ex.Message);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        object payload = ex is ValidationAppException validationEx
            ? new { title, status = (int)statusCode, errors = validationEx.Errors }
            : new { title, status = (int)statusCode, detail = ex.Message };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}

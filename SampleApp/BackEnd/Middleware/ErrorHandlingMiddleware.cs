using System.Net;
using System.Text.Json;

namespace BackEnd.Middleware;

/// <summary>
/// Global error handling middleware for structured error responses
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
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
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        var errorResponse = new ErrorResponse
        {
            ErrorCode = "INTERNAL_ERROR",
            ErrorMessage = "An unexpected error occurred. Please try again later.",
            Timestamp = DateTime.UtcNow,
            TraceId = context.TraceIdentifier
        };

        if (exception is ArgumentException argEx)
        {
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            errorResponse.ErrorCode = "VALIDATION_ERROR";
            errorResponse.ErrorMessage = argEx.Message;
        }

        var response = JsonSerializer.Serialize(errorResponse);
        return context.Response.WriteAsync(response);
    }
}

/// <summary>
/// Standard error response format
/// </summary>
public class ErrorResponse
{
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? TraceId { get; set; }
}

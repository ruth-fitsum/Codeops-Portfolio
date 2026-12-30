using AddisEats.Api.DTOs;

namespace AddisEats.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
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
        catch (Exception exception)
        {
            var correlationId = context.TraceIdentifier;
            _logger.LogError(
                "Unhandled {ExceptionType} while processing {Method}; CorrelationId {CorrelationId}",
                exception.GetType().Name,
                context.Request.Method,
                correlationId);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(ApiProblem.Create(
                context, StatusCodes.Status500InternalServerError, "INTERNAL_ERROR",
                "Internal server error", "An unexpected error occurred. Please try again later."), "application/problem+json");
        }
    }
}

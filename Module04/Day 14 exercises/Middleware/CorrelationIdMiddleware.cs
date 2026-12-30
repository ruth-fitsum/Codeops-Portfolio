using System.Text.RegularExpressions;

namespace AddisEats.Api.Middleware;

/// <summary>Establishes a correlation identifier and places it in the logging scope for the request.</summary>
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(
        RequestDelegate next,
        ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var suppliedId = context.Request.Headers[HeaderName].FirstOrDefault();
        // Reject long or unsafe values so this header cannot be used to smuggle PII or credentials into logs.
        var correlationId = !string.IsNullOrWhiteSpace(suppliedId)
            && suppliedId.Length <= 64
            && Regex.IsMatch(suppliedId, "^[A-Za-z0-9._-]+$", RegexOptions.CultureInvariant)
                ? suppliedId
                : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        // IncludeScopes=true in appsettings.json makes this value appear on logs from every
        // downstream component, including OrderService, without passing HttpContext into it.
        using (_logger.BeginScope("CorrelationId: {CorrelationId}", correlationId))
        {
            await _next(context);
        }
    }
}

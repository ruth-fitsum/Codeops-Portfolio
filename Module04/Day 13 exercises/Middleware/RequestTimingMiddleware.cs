using System.Diagnostics;
using Microsoft.AspNetCore.Routing;

namespace AddisEats.Api.Middleware;

/// <summary>Measures request duration and logs a privacy-safe endpoint identifier.</summary>
public sealed class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _logger;

    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var elapsedMs = stopwatch.Elapsed.TotalMilliseconds;
            var level = elapsedMs > 1000 ? LogLevel.Warning : LogLevel.Information;
            var endpoint = context.GetEndpoint();
            var routeTemplate = (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? "<unmatched-endpoint>";

            _logger.Log(level,
                "HTTP {Method} {RouteTemplate} returned {StatusCode} in {ElapsedMilliseconds:F2} ms; CorrelationId {CorrelationId}",
                context.Request.Method,
                routeTemplate,
                context.Response.StatusCode,
                elapsedMs,
                context.TraceIdentifier);
        }
    }
}

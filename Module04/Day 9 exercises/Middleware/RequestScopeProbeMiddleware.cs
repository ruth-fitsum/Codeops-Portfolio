using AddisEats.Api.Services;

namespace AddisEats.Api.Middleware;

public sealed class RequestScopeProbeMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestScopeProbeMiddleware> _logger;

    public RequestScopeProbeMiddleware(RequestDelegate next, ILogger<RequestScopeProbeMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // Scoped dependency is supplied here, by InvokeAsync, for each HTTP request.
    public async Task InvokeAsync(HttpContext context, RequestScopeProbe probe)
    {
        _logger.LogInformation("Scope probe: {Path}; ScopeInstanceId: {ScopeInstanceId}; CorrelationId: {CorrelationId}",
            context.Request.Path, probe.InstanceId, context.TraceIdentifier);
        await _next(context);
    }
}

using AddisEats.Api.Services;

namespace AddisEats.Api.Middleware;

// INTENTIONALLY INCORRECT EXPERIMENT. Do not register this in the final pipeline.
// Convention-based middleware is created for the application pipeline, not per request;
// putting a scoped dependency in this constructor causes a lifetime validation error.
public sealed class ConstructorInjectionExperimentMiddleware
{
    private readonly RequestDelegate _next;
    private readonly RequestScopeProbe _probe;

    public ConstructorInjectionExperimentMiddleware(RequestDelegate next, RequestScopeProbe probe)
    {
        _next = next;
        _probe = probe;
    }

    public Task InvokeAsync(HttpContext context) => _next(context);
}

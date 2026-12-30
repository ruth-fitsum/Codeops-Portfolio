using AddisEats.Api.DTOs;

namespace AddisEats.Api.Middleware;

public sealed class ApiKeyMiddleware
{
    private const string HeaderName = "X-Api-Key";
    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;

    // IConfiguration is application-wide; no scoped service is captured by this constructor.
    public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _configuration = configuration;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var suppliedKey = context.Request.Headers[HeaderName].FirstOrDefault();
        var expectedKey = _configuration["AdminApiKey"];

        if (string.IsNullOrWhiteSpace(suppliedKey) || string.IsNullOrWhiteSpace(expectedKey) ||
            !string.Equals(suppliedKey, expectedKey, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(ApiProblem.Create(
                context, StatusCodes.Status401Unauthorized, "API_KEY_REQUIRED",
                "Unauthorized", "A valid X-Api-Key header is required."), "application/problem+json");
            return; // Short-circuit: the admin controller endpoint is never invoked.
        }

        await _next(context);
    }
}

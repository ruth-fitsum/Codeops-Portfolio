namespace AddisEats.Api.Middleware;

public sealed class ApiKeyMiddleware
{
    private const string HeaderName = "X-Api-Key";
    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;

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
            await context.Response.WriteAsJsonAsync(new { error = "A valid X-Api-Key header is required." });
            return;
        }

        await _next(context);
    }
}

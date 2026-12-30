using System.Text.Json;
using System.Text.Json.Serialization;
using System.Reflection;
using Microsoft.OpenApi.Models;
using AddisEats.Api.DTOs;
using AddisEats.Api.Filters;
using AddisEats.Api.Middleware;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

// MVC filters are scoped services; this is safe because filters execute within an MVC request scope.
builder.Services.AddScoped<RejectUnknownQueryParametersFilter>();
builder.Services.AddScoped<AuditActionFilter>();

builder.Services.AddControllers(options =>
        options.Filters.AddService<RejectUnknownQueryParametersFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Register the audit filter globally so MVC actions are audited consistently.
builder.Services.Configure<MvcOptions>(options => options.Filters.AddService<AuditActionFilter>());
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(entry => entry.Key, entry => entry.Value!.Errors
                .Select(error => error.Exception is not null
                    ? "The request body contains invalid JSON or an unsupported value."
                    : string.IsNullOrWhiteSpace(error.ErrorMessage) ? "The supplied value is invalid." : error.ErrorMessage)
                .Distinct().ToArray());

        var detail = $"Request validation failed for {errors.Count} field(s).";
        return new ObjectResult(ApiProblem.Create(context.HttpContext, 400, "VALIDATION_ERROR",
            "Request validation failed", detail, errors)) { StatusCode = 400 };
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Addis Eats API",
        Version = "v1",
        Description = "Restaurant discovery, menu browsing, and order management API."
    });

    // Include XML summaries, parameter descriptions, examples, and response documentation.
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }
});

var origins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("FrontendPolicy", policy =>
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddSingleton<IOrderService, OrderService>();

// FUTURE: configure named or endpoint-specific rate-limit policies here before enabling UseRateLimiter below.
// builder.Services.AddRateLimiter(options => { ... });

// FUTURE: register an authentication scheme here before enabling UseAuthentication below.
// builder.Services.AddAuthentication(...).Add...;
// builder.Services.AddAuthorization();

var app = builder.Build();

// 1. FIRST: catch unhandled exceptions from every middleware and endpoint registered after this line.
app.UseMiddleware<ExceptionHandlingMiddleware>();

// 2. Establish TraceIdentifier and the response header before timing and application processing.
app.UseMiddleware<CorrelationIdMiddleware>();

// 3. Time all downstream processing; the correlation ID is now available to this log entry.
app.UseMiddleware<RequestTimingMiddleware>();

// 4. Turn otherwise-empty 4xx/5xx responses (for example, unmatched routes) into API error bodies.
app.UseStatusCodePages(async statusContext =>
{
    var context = statusContext.HttpContext;
    var status = context.Response.StatusCode;
    var (code, title, detail) = status switch
    {
        404 => ("ROUTE_NOT_FOUND", "Route not found", "The requested route or resource was not found."),
        405 => ("METHOD_NOT_ALLOWED", "Method not allowed", "This HTTP method is not supported for the requested route."),
        415 => ("UNSUPPORTED_MEDIA_TYPE", "Unsupported media type", "The request content type is not supported by this endpoint."),
        _ => ("HTTP_ERROR", "Request failed", "The request could not be completed.")
    };

    context.Response.ContentType = "application/problem+json";
    await context.Response.WriteAsJsonAsync(ApiProblem.Create(context, status, code, title, detail));
});

// 5. Redirect plain HTTP requests to HTTPS before routing and endpoint execution.
app.UseHttpsRedirection();

// 6. Select the endpoint so CORS and future endpoint-aware middleware can read its metadata.
app.UseRouting();

// 7. Apply the frontend policy after routing and before endpoints execute.
app.UseCors("FrontendPolicy");

// 8. FUTURE: enable after registering rate-limit policies; keep after routing for endpoint-specific policies.
// app.UseRateLimiter();

// 9. FUTURE: enable after registering an authentication scheme; populates HttpContext.User.
// app.UseAuthentication();

// 10. FUTURE: enable after authentication; evaluates endpoint authorization metadata.
// app.UseAuthorization();

// 11. Map creates an isolated /admin branch. The API-key middleware short-circuits before its controller route.
app.Map("/admin", adminBranch =>
{
    adminBranch.UseRouting();
    adminBranch.UseMiddleware<ApiKeyMiddleware>();
    adminBranch.UseEndpoints(endpoints =>
        endpoints.MapControllerRoute(
            name: "admin-dashboard",
            pattern: "dashboard",
            defaults: new { controller = "Admin", action = "Dashboard" }));
});

// Development-only diagnostics are registered after the shared middleware so they receive correlation and timing.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/api/v1/test-errors/throw", () =>
        throw new InvalidOperationException("Deliberate middleware test exception."));
}

// 12. Map the ordinary attribute-routed API controllers after the middleware pipeline is configured.
app.MapControllers();

app.Run();

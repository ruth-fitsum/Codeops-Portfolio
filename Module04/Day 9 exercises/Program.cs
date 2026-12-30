using System.Text.Json;
using System.Text.Json.Serialization;
using AddisEats.Api.Authentication;
using AddisEats.Api.DTOs;
using AddisEats.Api.Filters;
using AddisEats.Api.Middleware;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<RejectUnknownQueryParametersFilter>();
builder.Services.AddScoped<AuditActionFilter>();
builder.Services.AddScoped<RequestScopeProbe>();
builder.Services.AddAuthentication(DemoHeaderAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, DemoHeaderAuthenticationHandler>(
        DemoHeaderAuthenticationHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();

builder.Services.AddControllers(options =>
        options.Filters.AddService<RejectUnknownQueryParametersFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Register the audit filter globally as a service filter, alongside the query filter.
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
        return new ObjectResult(ApiProblem.Create(context.HttpContext, 400, "VALIDATION_ERROR", "Request validation failed", detail, errors)) { StatusCode = 400 };
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var origins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("FrontendPolicy", policy =>
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddSingleton<IOrderService, OrderService>();

var app = builder.Build();

// 1. Assign the correlation ID before anything that should be included in request logs.
app.UseMiddleware<CorrelationIdMiddleware>();
// 2. Time the rest of the pipeline; it can now log the correlation ID.
app.UseMiddleware<RequestTimingMiddleware>();
// 3. Convert downstream unhandled exceptions into the API's standard 500 response.
app.UseMiddleware<ExceptionHandlingMiddleware>();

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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/api/v1/test-errors/throw", () => throw new InvalidOperationException("Deliberate middleware test exception."));
}

app.UseHttpsRedirection();
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();

// Map creates a separate branch for /admin. The API-key middleware protects only that branch.
app.Map("/admin", adminBranch =>
{
    adminBranch.UseMiddleware<ApiKeyMiddleware>();
    adminBranch.Run(async context =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { message = "Admin branch access granted." });
    });
});

// The scoped service is resolved per request by InvokeAsync, not by the middleware constructor.
app.UseMiddleware<RequestScopeProbeMiddleware>();
app.MapGet("/api/v1/diagnostics/scope", (RequestScopeProbe probe) =>
    Results.Ok(new { message = "Inspect the matching middleware log entry.", scopeInstanceId = probe.InstanceId }));
app.MapControllers();
app.Run();

using Day20MiniProject.Configuration;
using Day20MiniProject.Domain;
using Day20MiniProject.Endpoints;
using Day20MiniProject.Hubs;
using Day20MiniProject.Infrastructure;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Services.AddPlatformOptions();
builder.Services.AddSingleton<IOrderStore, ResilientOrderStore>();
builder.Services.AddSingleton<IOrderEventSink, FiveStepOrderEventSink>();
builder.Services.AddSingleton<FiveStepOrderEventSink>(sp => (FiveStepOrderEventSink)sp.GetRequiredService<IOrderEventSink>());

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddSignalR();

builder.Services.AddHealthChecks()
    .AddCheck("core-order-store", () => HealthCheckResult.Healthy("Order store ready"), tags: ["ready"]);

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapPlatformEndpoints();
app.MapHub<OrderHub>("/hubs/orders").RequireAuthorization();

app.Run();

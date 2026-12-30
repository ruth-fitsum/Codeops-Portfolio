using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Controllers;
using ClinicScheduling.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<FeatureFlagsOptions>(builder.Configuration.GetSection("FeatureFlags"));

var store = new ClinicStoreAndConcurrencyGuard();
store.SeedDefaults();
builder.Services.AddSingleton(store);
builder.Services.AddSingleton<ISlotConcurrencyGuard>(sp => sp.GetRequiredService<ClinicStoreAndConcurrencyGuard>());

builder.Services.AddSingleton<FakeBackgroundAuditService>();
builder.Services.AddSingleton<IBackgroundAuditQueue>(sp => sp.GetRequiredService<FakeBackgroundAuditService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<FakeBackgroundAuditService>());

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddDocumentedSwagger();

builder.Services.AddAuthentication(DemoBearerAuthHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, DemoBearerAuthHandler>(DemoBearerAuthHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

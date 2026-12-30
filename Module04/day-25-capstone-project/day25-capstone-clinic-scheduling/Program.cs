using ClinicScheduling.Capstone.Contracts;
using ClinicScheduling.Capstone.Controllers;
using ClinicScheduling.Capstone.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<CapstoneFeatureFlags>(builder.Configuration.GetSection("FeatureFlags"));

var store = new CapstoneClinicStore();
store.SeedDefaults();
builder.Services.AddSingleton(store);
builder.Services.AddSingleton<ISlotConcurrencyGuard>(sp => sp.GetRequiredService<CapstoneClinicStore>());

builder.Services.AddSingleton<FakeBackgroundAuditService>();
builder.Services.AddSingleton<IBackgroundAuditQueue>(sp => sp.GetRequiredService<FakeBackgroundAuditService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<FakeBackgroundAuditService>());

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IClinicCapstoneService, ClinicCapstoneService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCapstoneSwagger();

builder.Services.AddAuthentication(CapstoneBearerHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, CapstoneBearerHandler>(CapstoneBearerHandler.SchemeName, _ => { });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

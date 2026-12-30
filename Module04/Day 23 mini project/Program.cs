using ClinicScheduling.Api.Common;
using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Controllers;
using ClinicScheduling.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ClinicPlatformStore>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IClinicAccessService, ClinicAccessService>();
builder.Services.AddSingleton<IAuthorizationHandler, ResourceOwnershipAuthorizationHandler>();

builder.Services.AddAuthentication(ClinicBearerAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, ClinicBearerAuthenticationHandler>(
        ClinicBearerAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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

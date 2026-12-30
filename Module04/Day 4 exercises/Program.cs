using AddisEats.Api.Authentication;
using AddisEats.Api.Options;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Exercise 3: real clock implementation.
// Exercise 4: replace this ONE line with AddTransient or AddScoped to compare lifetimes.
builder.Services.AddSingleton<IClock, CapturedClock>();

// Exercise 5: change only this line to switch payment providers.
builder.Services.AddScoped<IPaymentProvider, TeleBirrProvider>();

builder.Services.Configure<DeliveryOptions>(builder.Configuration.GetSection("Delivery"));
builder.Services.AddScoped<IOrderAudit, OrderAudit>();

builder.Services.AddAuthentication("ApiKey")
    .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>("ApiKey", _ => { });
builder.Services.AddAuthorization();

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

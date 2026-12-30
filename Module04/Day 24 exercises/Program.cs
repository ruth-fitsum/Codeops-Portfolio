using ClinicScheduling.Api.Contracts;
using ClinicScheduling.Api.Controllers;
using ClinicScheduling.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AuditLogOptions>(builder.Configuration.GetSection("AuditLog"));
builder.Services.AddSingleton<ClinicHardeningStore>();
builder.Services.AddSingleton<IConcurrencyGuard>(sp => sp.GetRequiredService<ClinicHardeningStore>());
builder.Services.AddSingleton<IAuditLogger, FakeAuditLogger>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddJwtBearerSwagger();
builder.Services.AddAuthentication();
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

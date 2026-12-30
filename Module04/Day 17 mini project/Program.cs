using Day17MiniProject.Ai;
using Day17MiniProject.Complaints;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// ApiKey is read from configuration / dotnet user-secrets ("Ai:ApiKey"); never hardcoded in source.
builder.Services.Configure<AiOptions>(builder.Configuration.GetSection("Ai"));

builder.Services.AddHttpClient<HttpAiClient>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<AiOptions>>().Value;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds > 0 ? opts.TimeoutSeconds : 10);
});

builder.Services.AddSingleton<IComplaintRepository, InMemoryComplaintRepository>();
builder.Services.AddSingleton<ComplaintClassificationQueue>();
builder.Services.AddSingleton<IOrderAuthorizationService, DemoOrderAuthorizationService>();

builder.Services.AddSingleton<IAiClient>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<AiOptions>>().Value;
    if (!opts.Enabled)
    {
        return new DisabledAiClient();
    }

    var httpClient = sp.GetRequiredService<HttpClient>();
    var logger = sp.GetRequiredService<ILogger<HttpAiClient>>();
    return new ContentHashCachingAiClient(new HttpAiClient(httpClient, Options.Create(opts), logger));
});

builder.Services.AddHostedService<ComplaintClassificationBackgroundWorker>();
builder.Services.AddControllers();
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

sealed class DemoOrderAuthorizationService : IOrderAuthorizationService
{
    public Task<bool> IsAuthorizedForOrderAsync(int orderId, System.Security.Claims.ClaimsPrincipal user, CancellationToken ct = default)
        => Task.FromResult(true);
}

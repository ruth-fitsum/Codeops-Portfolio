using Day17AiComplaints.Ai;
using Day17AiComplaints.Complaints;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// API key comes from configuration / dotnet user-secrets ("Ai:ApiKey"), never hardcoded.
builder.Services.Configure<AiOptions>(builder.Configuration.GetSection("Ai"));

builder.Services.AddHttpClient<HttpAiClient>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<AiOptions>>().Value;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<IComplaintStore, InMemoryComplaintStore>();
builder.Services.AddSingleton<IDefaultComplaintQueue, InMemoryDefaultComplaintQueue>();
builder.Services.AddSingleton<IOrderAccessService, AllowAllOrdersForDemo>();

builder.Services.AddSingleton<IAiClient>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<AiOptions>>().Value;
    if (!opts.Enabled)
    {
        return new FakeAiClient();
    }

    var httpClient = sp.GetRequiredService<HttpClient>();
    return new CachingAiClient(new HttpAiClient(httpClient, Options.Create(opts)));
});

builder.Services.AddControllers();
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

sealed class AllowAllOrdersForDemo : IOrderAccessService
{
    public Task<bool> UserCanAccessOrderAsync(int orderId, System.Security.Claims.ClaimsPrincipal user, CancellationToken ct = default)
        => Task.FromResult(true);
}

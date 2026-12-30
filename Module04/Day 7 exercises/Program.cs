using System.Text.Json;
using System.Text.Json.Serialization;
using AddisEats.Api.Services;
using AddisEats.Api.Filters;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<RejectUnknownQueryParametersFilter>();
builder.Services.AddControllers(options => options.Filters.AddService<RejectUnknownQueryParametersFilter>()).AddJsonOptions(o => {
 o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
 o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
 o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var origins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy("FrontendPolicy", p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddSingleton<IOrderService, OrderService>();
var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseHttpsRedirection(); app.UseCors("FrontendPolicy"); app.UseAuthorization(); app.MapControllers(); app.Run();

using System.Text.Json;
using System.Text.Json.Serialization;
using AddisEats.Api.DTOs;
using AddisEats.Api.Filters;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<RejectUnknownQueryParametersFilter>();
builder.Services.AddControllers(options => options.Filters.AddService<RejectUnknownQueryParametersFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var details = ApiProblem.Create(context.HttpContext, 400, "VALIDATION_ERROR", "Request validation failed",
            string.Join(" ", context.ModelState.Values.SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "A supplied value is invalid." : e.ErrorMessage)));
        return new ObjectResult(details) { StatusCode = 400 };
    };
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var origins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("FrontendPolicy",
    policy => policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddSingleton<IOrderService, OrderService>();
var app = builder.Build();
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    context.Response.StatusCode = 500;
    var problem = ApiProblem.Create(context, 500, "INTERNAL_ERROR", "Internal server error",
        "An unexpected error occurred. Please try again later.");
    await context.Response.WriteAsJsonAsync(problem);
}));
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
    await context.Response.WriteAsJsonAsync(ApiProblem.Create(context, status, code, title, detail));
});
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseHttpsRedirection();
app.UseCors("FrontendPolicy");
app.UseAuthorization();
app.MapControllers();
app.Run();

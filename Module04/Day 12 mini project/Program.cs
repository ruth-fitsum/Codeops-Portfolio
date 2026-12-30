using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AddisEats.Api.Authorization;
using AddisEats.Api.DTOs;
using AddisEats.Api.Filters;
using AddisEats.Api.Middleware;
using AddisEats.Api.OpenApi;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<RejectUnknownQueryParametersFilter>();
builder.Services.AddScoped<AuditActionFilter>();

builder.Services.AddControllers(options =>
        options.Filters.AddService<RejectUnknownQueryParametersFilter>())
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<MvcOptions>(options => options.Filters.AddService<AuditActionFilter>());
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(entry => entry.Key, entry => entry.Value!.Errors
                .Select(error => error.Exception is not null
                    ? "The request body contains invalid JSON or an unsupported value."
                    : string.IsNullOrWhiteSpace(error.ErrorMessage) ? "The supplied value is invalid." : error.ErrorMessage)
                .Distinct().ToArray());

        var detail = $"Request validation failed for {errors.Count} field(s).";
        return new ObjectResult(ApiProblem.Create(context.HttpContext, 400, "VALIDATION_ERROR",
            "Request validation failed", detail, errors)) { StatusCode = 400 };
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Addis Eats API",
        Version = "v1",
        Description = "REST API for discovering restaurants, browsing menus, and placing and managing food orders."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
    options.SchemaFilter<DtoExamplesSchemaFilter>();
    options.ParameterFilter<DtoParameterExamplesFilter>();
    options.TagActionsBy(apiDescription =>
    {
        var controllerName = apiDescription.ActionDescriptor.RouteValues["controller"];
        var tag = controllerName switch
        {
            "Auth" => "Authentication",
            "Orders" => "Orders",
            "Restaurants" => "Restaurants",
            "Admin" => "Administration",
            _ => "Other"
        };
        return new[] { tag };
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT bearer token."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var origins = builder.Configuration.GetSection("Frontend:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("FrontendPolicy", policy =>
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "AddisEats.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "AddisEats.Clients";
var jwtSigningKey = builder.Configuration["Jwt:SigningKey"] ?? "DevOnlySuperSecretKeyForAddisEatsDay11AtLeast32Chars!";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AddisEatsPolicies.VerifiedRestaurant, policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("Restaurant")
              .RequireClaim("verified", "true"));
});

builder.Services.AddSingleton<IAuthorizationHandler, OrderReadOwnerHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderReadRestaurantHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderReadCourierHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderUpdateCustomerHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderUpdateRestaurantHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OrderUpdateCourierHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, RestaurantOwnerHandler>();

builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddSingleton<IOrderService, OrderService>();
builder.Services.AddSingleton<IAuthService, AuthService>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestTimingMiddleware>();

app.UseStatusCodePages(async statusContext =>
{
    var context = statusContext.HttpContext;
    var status = context.Response.StatusCode;
    var (code, title, detail) = status switch
    {
        401 => ("UNAUTHORIZED", "Unauthorized", "Authentication is required or the supplied token is invalid."),
        403 => ("FORBIDDEN", "Forbidden", "You do not have permission to perform this action."),
        404 => ("ROUTE_NOT_FOUND", "Route not found", "The requested route or resource was not found."),
        405 => ("METHOD_NOT_ALLOWED", "Method not allowed", "This HTTP method is not supported for the requested route."),
        415 => ("UNSUPPORTED_MEDIA_TYPE", "Unsupported media type", "The request content type is not supported by this endpoint."),
        _ => ("HTTP_ERROR", "Request failed", "The request could not be completed.")
    };

    context.Response.ContentType = "application/problem+json";
    await context.Response.WriteAsJsonAsync(ApiProblem.Create(context, status, code, title, detail), "application/problem+json");
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("FrontendPolicy");

app.UseAuthentication();
app.UseAuthorization();

app.Map("/admin", adminBranch =>
{
    adminBranch.UseRouting();
    adminBranch.UseMiddleware<ApiKeyMiddleware>();
    adminBranch.UseEndpoints(endpoints =>
        endpoints.MapControllerRoute(
            name: "admin-dashboard",
            pattern: "dashboard",
            defaults: new { controller = "Admin", action = "Dashboard" }));
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/api/v1/test-errors/throw", () =>
        throw new InvalidOperationException("Deliberate middleware test exception.")).AllowAnonymous();
}

app.MapControllers();

app.Run();

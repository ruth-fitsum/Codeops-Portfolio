using System.Security.Claims;
using Day14UploadStorage.Authorization;
using Day14UploadStorage.Contracts;
using Day14UploadStorage.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("MenuPhotoRead", p => p.Requirements.Add(new MenuPhotoAccessRequirement { RequireWrite = false }));
    options.AddPolicy("MenuPhotoWrite", p => p.Requirements.Add(new MenuPhotoAccessRequirement { RequireWrite = true }));
    options.AddPolicy("DeliveryConfirmationRead", p => p.Requirements.Add(new DeliveryConfirmationAccessRequirement { RequireWrite = false }));
    options.AddPolicy("DeliveryConfirmationWrite", p => p.Requirements.Add(new DeliveryConfirmationAccessRequirement { RequireWrite = true }));
});

builder.Services.AddSingleton<IAuthorizationHandler, MenuPhotoAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, DeliveryConfirmationAuthorizationHandler>();

var menus = new Dictionary<Guid, MenuItemRecord>();
var deliveries = new Dictionary<Guid, DeliveryRecord>();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

app.MapPut("/api/menus/{menuItemId:guid}/photo", async (
    Guid menuItemId,
    IFormFile file,
    ClaimsPrincipal user,
    IAuthorizationService authService,
    IFileStorage storage,
    CancellationToken ct) =>
{
    if (!menus.TryGetValue(menuItemId, out var menu))
    {
        return Results.Json(new { error = "FILE_NOT_FOUND", message = "Menu item not found." }, statusCode: 404);
    }

    var auth = await authService.AuthorizeAsync(user, menu, "MenuPhotoWrite");
    if (!auth.Succeeded)
    {
        return Results.Json(new { error = "UPLOAD_FORBIDDEN", message = "Not authorized to update this menu photo." }, statusCode: 403);
    }

    if (file is null || file.Length == 0)
    {
        return Results.Json(new { error = "UPLOAD_EMPTY_FILE", message = "A non-empty photo file is required." }, statusCode: 400);
    }

    await using var stream = file.OpenReadStream();
    var result = await storage.SaveAsync(
        stream,
        file.FileName,
        file.ContentType,
        UploadCategory.MenuPhoto,
        existingStorageKeyToReplace: menu.PhotoStorageKey,
        cancellationToken: ct);

    if (!result.IsSuccess)
    {
        return Results.Json(new { error = result.Error!.Code, message = result.Error.Message }, statusCode: result.Error.StatusCode);
    }

    menus[menuItemId] = menu with
    {
        PhotoStorageKey = result.Value!.StorageKey,
        PhotoDisplayName = result.Value.DisplayName,
        PhotoContentType = result.Value.ContentType
    };

    return Results.Ok(new
    {
        menuItemId,
        displayName = result.Value.DisplayName,
        contentType = result.Value.ContentType,
        sizeBytes = result.Value.SizeBytes
    });
}).RequireAuthorization().DisableAntiforgery();

app.MapGet("/api/menus/{menuItemId:guid}/photo", async (
    Guid menuItemId,
    ClaimsPrincipal user,
    IAuthorizationService authService,
    IFileStorage storage,
    HttpResponse response,
    CancellationToken ct) =>
{
    if (!menus.TryGetValue(menuItemId, out var menu) || string.IsNullOrWhiteSpace(menu.PhotoStorageKey))
    {
        return Results.Json(new { error = "FILE_NOT_FOUND", message = "Menu photo not found." }, statusCode: 404);
    }

    var auth = await authService.AuthorizeAsync(user, menu, "MenuPhotoRead");
    if (!auth.Succeeded)
    {
        return Results.Json(new { error = "UPLOAD_FORBIDDEN", message = "Not authorized to view this menu photo." }, statusCode: 403);
    }

    var opened = await storage.OpenReadAsync(
        menu.PhotoStorageKey,
        menu.PhotoDisplayName ?? "menu-photo",
        menu.PhotoContentType ?? "image/jpeg",
        ct);

    if (!opened.IsSuccess)
    {
        return Results.Json(new { error = opened.Error!.Code, message = opened.Error.Message }, statusCode: opened.Error.StatusCode);
    }

    response.Headers[HeaderNames.CacheControl] = "public, max-age=86400";
    return Results.File(opened.Value!.Content, opened.Value.ContentType, fileDownloadName: opened.Value.DisplayName);
});

app.MapPut("/api/deliveries/{deliveryId:guid}/confirmation", async (
    Guid deliveryId,
    IFormFile file,
    ClaimsPrincipal user,
    IAuthorizationService authService,
    IFileStorage storage,
    CancellationToken ct) =>
{
    if (!deliveries.TryGetValue(deliveryId, out var delivery))
    {
        return Results.Json(new { error = "FILE_NOT_FOUND", message = "Delivery not found." }, statusCode: 404);
    }

    var auth = await authService.AuthorizeAsync(user, delivery, "DeliveryConfirmationWrite");
    if (!auth.Succeeded)
    {
        return Results.Json(new { error = "UPLOAD_FORBIDDEN", message = "Not authorized to upload delivery confirmation." }, statusCode: 403);
    }

    if (file is null || file.Length == 0)
    {
        return Results.Json(new { error = "UPLOAD_EMPTY_FILE", message = "A non-empty file is required." }, statusCode: 400);
    }

    await using var stream = file.OpenReadStream();
    var result = await storage.SaveAsync(
        stream,
        file.FileName,
        file.ContentType,
        UploadCategory.DeliveryConfirmation,
        existingStorageKeyToReplace: delivery.ConfirmationStorageKey,
        cancellationToken: ct);

    if (!result.IsSuccess)
    {
        return Results.Json(new { error = result.Error!.Code, message = result.Error.Message }, statusCode: result.Error.StatusCode);
    }

    deliveries[deliveryId] = delivery with
    {
        ConfirmationStorageKey = result.Value!.StorageKey,
        ConfirmationDisplayName = result.Value.DisplayName,
        ConfirmationContentType = result.Value.ContentType
    };

    return Results.Ok(new
    {
        deliveryId,
        displayName = result.Value.DisplayName,
        contentType = result.Value.ContentType,
        sizeBytes = result.Value.SizeBytes
    });
}).RequireAuthorization().DisableAntiforgery();

app.MapGet("/api/deliveries/{deliveryId:guid}/confirmation", async (
    Guid deliveryId,
    ClaimsPrincipal user,
    IAuthorizationService authService,
    IFileStorage storage,
    HttpResponse response,
    CancellationToken ct) =>
{
    if (!deliveries.TryGetValue(deliveryId, out var delivery) || string.IsNullOrWhiteSpace(delivery.ConfirmationStorageKey))
    {
        return Results.Json(new { error = "FILE_NOT_FOUND", message = "Delivery confirmation not found." }, statusCode: 404);
    }

    var auth = await authService.AuthorizeAsync(user, delivery, "DeliveryConfirmationRead");
    if (!auth.Succeeded)
    {
        return Results.Json(new { error = "UPLOAD_FORBIDDEN", message = "Not authorized to view this delivery confirmation." }, statusCode: 403);
    }

    var opened = await storage.OpenReadAsync(
        delivery.ConfirmationStorageKey,
        delivery.ConfirmationDisplayName ?? "delivery-confirmation",
        delivery.ConfirmationContentType ?? "application/octet-stream",
        ct);

    if (!opened.IsSuccess)
    {
        return Results.Json(new { error = opened.Error!.Code, message = opened.Error.Message }, statusCode: opened.Error.StatusCode);
    }

    response.Headers[HeaderNames.CacheControl] = "private, no-store";
    response.Headers[HeaderNames.Pragma] = "no-cache";
    return Results.File(opened.Value!.Content, opened.Value.ContentType, fileDownloadName: opened.Value.DisplayName);
}).RequireAuthorization();

app.Run();

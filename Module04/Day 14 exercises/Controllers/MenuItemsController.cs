using AddisEats.Api.Authorization;
using AddisEats.Api.DTOs;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using AddisEats.Api.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Menu Items")]
[Route("api/v1/menu-items")]
public sealed class MenuItemsController : ControllerBase
{
    private const long MaxPhotoBytes = 5 * 1024 * 1024; // 5 MB
    private const string MenuPhotoBucket = "menu-photos";

    private readonly IRestaurantService _restaurants;
    private readonly IFileStorage _storage;
    private readonly IAuthorizationService _authorizationService;

    public MenuItemsController(
        IRestaurantService restaurants,
        IFileStorage storage,
        IAuthorizationService authorizationService)
    {
        _restaurants = restaurants;
        _storage = storage;
        _authorizationService = authorizationService;
    }

    private (Restaurant? Restaurant, MenuItem? MenuItem) FindMenuItem(int menuItemId)
    {
        for (var rId = 1; rId <= 20; rId++)
        {
            var rResult = _restaurants.GetById(rId);
            if (!rResult.IsSuccess || rResult.Value is null) continue;
            var item = rResult.Value.MenuItems.FirstOrDefault(m => m.Id == menuItemId);
            if (item is not null)
            {
                return (rResult.Value, item);
            }
        }
        return (null, null);
    }

    /// <summary>Uploads or replaces a menu item photo (restricted to owning verified restaurant, max 5 MB).</summary>
    [HttpPost("{id:int}/photo")]
    [Authorize(Roles = "Restaurant")]
    [Authorize(Policy = AddisEatsPolicies.VerifiedRestaurant)]
    [RequestSizeLimit(MaxPhotoBytes)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(PhotoUploadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PhotoUploadResponse>> UploadPhoto(int id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status400BadRequest,
                "FILE_REQUIRED", "File required", "A non-empty photo file is required.");
        }

        var (restaurant, menuItem) = FindMenuItem(id);
        if (restaurant is null || menuItem is null)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "MENU_ITEM_NOT_FOUND", "Menu item not found", $"Menu item {id} was not found.");
        }

        var ownership = await _authorizationService.AuthorizeAsync(User, restaurant, new RestaurantOwnershipRequirement());
        if (!ownership.Succeeded)
        {
            return Forbid();
        }

        if (file.Length > MaxPhotoBytes)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status413PayloadTooLarge,
                "FILE_TOO_LARGE", "File too large", "Photo size must not exceed 5 MB.");
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!LocalFileStorage.IsExtensionAllowed(ext))
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status400BadRequest,
                "UNSUPPORTED_FILE_EXTENSION", "Unsupported file extension",
                "Only .jpg, .jpeg, .png, and .webp files are allowed.");
        }

        var declaredContentType = file.ContentType ?? "";
        if (!LocalFileStorage.IsDeclaredContentTypeAllowed(ext, declaredContentType))
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status415UnsupportedMediaType,
                "UNSUPPORTED_MEDIA_TYPE", "Unsupported content type",
                "Declared content type does not match the allowed image format.");
        }

        await using var stream = file.OpenReadStream();
        if (!LocalFileStorage.HasValidMagicBytes(stream, ext, out var detectedContentType))
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status400BadRequest,
                "INVALID_FILE_SIGNATURE", "Invalid file signature",
                "File content does not match a valid image signature.");
        }

        // Rewind stream before saving so full file bytes are persisted
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        var existingFileName = menuItem.PhotoFileName;
        var stored = await _storage.SaveAsync(
            MenuPhotoBucket,
            stream,
            file.FileName,
            detectedContentType,
            existingStoredFileName: existingFileName,
            cancellationToken: cancellationToken);

        menuItem.PhotoFileName = stored.StoredFileName;
        menuItem.PhotoOriginalName = stored.OriginalFileName;
        menuItem.PhotoContentType = stored.ContentType;

        var readUrl = Url.Action(nameof(GetPhoto), new { id }) ?? $"/api/v1/menu-items/{id}/photo";
        var response = new PhotoUploadResponse(
            Id: id,
            StoredFileName: stored.StoredFileName,
            OriginalFileName: stored.OriginalFileName,
            ContentType: stored.ContentType,
            SizeBytes: stored.SizeBytes,
            ReadUrl: readUrl);

        return CreatedAtAction(nameof(GetPhoto), new { id }, response);
    }

    /// <summary>Retrieves a menu item photo with public cache headers.</summary>
    [HttpGet("{id:int}/photo")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        var (_, menuItem) = FindMenuItem(id);
        if (menuItem is null || string.IsNullOrWhiteSpace(menuItem.PhotoFileName))
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "PHOTO_NOT_FOUND", "Photo not found", $"No photo found for menu item {id}.");
        }

        var opened = await _storage.OpenReadAsync(MenuPhotoBucket, menuItem.PhotoFileName, cancellationToken);
        if (opened is null)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "PHOTO_NOT_FOUND", "Photo not found", "Stored photo file was not found.");
        }

        Response.Headers[HeaderNames.CacheControl] = "public, max-age=86400";
        return File(opened.Value.Content, opened.Value.ContentType);
    }
}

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
[Tags("Order Confirmations")]
[Route("api/v1/orders")]
public sealed class OrderConfirmationsController : ControllerBase
{
    private const long MaxPhotoBytes = 5 * 1024 * 1024;
    private const string ConfirmationBucket = "delivery-confirmations";

    private readonly IOrderService _orders;
    private readonly IFileStorage _storage;
    private readonly IAuthorizationService _authorizationService;

    public OrderConfirmationsController(
        IOrderService orders,
        IFileStorage storage,
        IAuthorizationService authorizationService)
    {
        _orders = orders;
        _storage = storage;
        _authorizationService = authorizationService;
    }

    /// <summary>Uploads delivery confirmation photo for an order (Courier or authorized participant).</summary>
    [HttpPost("{id:int}/confirmation-photo")]
    [Authorize(Roles = "Courier")]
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
    public async Task<ActionResult<PhotoUploadResponse>> UploadConfirmationPhoto(int id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status400BadRequest,
                "FILE_REQUIRED", "File required", "A non-empty confirmation photo is required.");
        }

        var orderResult = _orders.GetById(id);
        if (!orderResult.IsSuccess || orderResult.Value is null)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "ORDER_NOT_FOUND", "Order not found", $"Order {id} was not found.");
        }

        var order = orderResult.Value;
        var courierCheck = await _authorizationService.AuthorizeAsync(
            User, (order, OrderStatus.Delivered), new OrderUpdateRequirement());
        if (!courierCheck.Succeeded && order.CourierId != User.GetUserId())
        {
            return Forbid();
        }

        if (file.Length > MaxPhotoBytes)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status413PayloadTooLarge,
                "FILE_TOO_LARGE", "File too large", "Confirmation photo must not exceed 5 MB.");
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

        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        var stored = await _storage.SaveAsync(
            ConfirmationBucket,
            stream,
            file.FileName,
            detectedContentType,
            existingStoredFileName: order.DeliveryConfirmationFileName,
            cancellationToken: cancellationToken);

        order.DeliveryConfirmationFileName = stored.StoredFileName;
        order.DeliveryConfirmationOriginalName = stored.OriginalFileName;
        order.DeliveryConfirmationContentType = stored.ContentType;

        var readUrl = Url.Action(nameof(GetConfirmationPhoto), new { id }) ?? $"/api/v1/orders/{id}/confirmation-photo";
        return CreatedAtAction(nameof(GetConfirmationPhoto), new { id }, new PhotoUploadResponse(
            Id: id,
            StoredFileName: stored.StoredFileName,
            OriginalFileName: stored.OriginalFileName,
            ContentType: stored.ContentType,
            SizeBytes: stored.SizeBytes,
            ReadUrl: readUrl));
    }

    /// <summary>Retrieves a delivery confirmation photo with private, no-store cache headers.</summary>
    [HttpGet("{id:int}/confirmation-photo")]
    [Authorize(Roles = "Customer,Restaurant,Courier")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetConfirmationPhoto(int id, CancellationToken cancellationToken)
    {
        var orderResult = _orders.GetById(id);
        if (!orderResult.IsSuccess || orderResult.Value is null)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "ORDER_NOT_FOUND", "Order not found", $"Order {id} was not found.");
        }

        var order = orderResult.Value;
        var readCheck = await _authorizationService.AuthorizeAsync(User, order, new OrderReadRequirement());
        if (!readCheck.Succeeded)
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(order.DeliveryConfirmationFileName))
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "PHOTO_NOT_FOUND", "Confirmation photo not found", "No confirmation photo has been uploaded for this order.");
        }

        var opened = await _storage.OpenReadAsync(ConfirmationBucket, order.DeliveryConfirmationFileName, cancellationToken);
        if (opened is null)
        {
            return ApiProblem.Result(HttpContext, StatusCodes.Status404NotFound,
                "PHOTO_NOT_FOUND", "Confirmation photo not found", "Stored confirmation photo was not found.");
        }

        Response.Headers[HeaderNames.CacheControl] = "private, no-store";
        Response.Headers["Pragma"] = "no-cache";
        return File(opened.Value.Content, opened.Value.ContentType);
    }
}

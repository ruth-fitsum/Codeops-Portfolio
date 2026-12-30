using System.Security.Claims;
using Day17AiComplaints.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Day17AiComplaints.Complaints;

public sealed record CreateComplaintRequest(string Text);

public sealed record StoredComplaint(
    Guid ComplaintId,
    int OrderId,
    string UserId,
    string Text,
    string Category,
    double Confidence,
    DateTimeOffset CreatedAtUtc
);

public interface IOrderAccessService
{
    Task<bool> UserCanAccessOrderAsync(int orderId, ClaimsPrincipal user, CancellationToken ct = default);
}

public interface IComplaintStore
{
    Task SaveAsync(StoredComplaint complaint, CancellationToken ct = default);
    IReadOnlyList<StoredComplaint> All { get; }
}

public interface IDefaultComplaintQueue
{
    Task EnqueueAsync(StoredComplaint complaint, CancellationToken ct = default);
    IReadOnlyList<StoredComplaint> Queued { get; }
}

public sealed class InMemoryComplaintStore : IComplaintStore
{
    private readonly List<StoredComplaint> _items = [];
    public IReadOnlyList<StoredComplaint> All => _items;
    public Task SaveAsync(StoredComplaint complaint, CancellationToken ct = default)
    {
        _items.Add(complaint);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryDefaultComplaintQueue : IDefaultComplaintQueue
{
    private readonly List<StoredComplaint> _items = [];
    public IReadOnlyList<StoredComplaint> Queued => _items;
    public Task EnqueueAsync(StoredComplaint complaint, CancellationToken ct = default)
    {
        _items.Add(complaint);
        return Task.CompletedTask;
    }
}

[ApiController]
[Route("api/v1/orders/{id:int}/complaints")]
[Authorize]
public sealed class OrderComplaintsController(
    IOrderAccessService orderAccess,
    IAiClient aiClient,
    IComplaintStore store,
    IDefaultComplaintQueue defaultQueue,
    ILogger<OrderComplaintsController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromRoute] int id,
        [FromBody] CreateComplaintRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return BadRequest(new { error = "Complaint text is required." });
        }

        if (!await orderAccess.UserCanAccessOrderAsync(id, User, cancellationToken))
        {
            return Forbid();
        }

        var (sanitizedText, beforeLen, afterLen) = ComplaintPromptAndSanitizer.StripPhoneNumbers(request.Text);
        logger.LogInformation(
            "Complaint phone redaction for order {OrderId}: length before={BeforeLen}, length after={AfterLen}",
            id, beforeLen, afterLen);

        var classificationResult = await aiClient.ClassifyComplaintAsync(sanitizedText, cancellationToken);
        var classification = classificationResult.IsSuccess && classificationResult.Value is not null
            ? classificationResult.Value
            : new Classification("Other", 0.0, UsedFallbackOther: true, ValidationReason: classificationResult.Error);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "anonymous";
        var complaint = new StoredComplaint(
            ComplaintId: Guid.NewGuid(),
            OrderId: id,
            UserId: userId,
            Text: request.Text,
            Category: classification.Category,
            Confidence: classification.Confidence,
            CreatedAtUtc: DateTimeOffset.UtcNow
        );

        await store.SaveAsync(complaint, cancellationToken);

        if (classification.UsedFallbackOther || string.Equals(classification.Category, "Other", StringComparison.Ordinal))
        {
            await defaultQueue.EnqueueAsync(complaint, cancellationToken);
        }

        return StatusCode(StatusCodes.Status201Created, new
        {
            complaint.ComplaintId,
            complaint.OrderId,
            complaint.Category,
            complaint.Confidence,
            complaint.CreatedAtUtc
        });
    }
}

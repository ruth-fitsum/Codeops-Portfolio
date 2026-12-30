using System.Security.Claims;
using System.Threading.Channels;
using Day17MiniProject.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Day17MiniProject.Complaints;

public sealed record ComplaintSubmissionRequest(string Text);

public sealed record ComplaintRecord(
    Guid ComplaintId,
    int OrderId,
    string CustomerUserId,
    string Text,
    string? ClassificationCategory,
    double? ClassificationConfidence,
    DateTimeOffset CreatedAtUtc
);

public sealed record ClassificationJob(Guid ComplaintId, string SanitizedText);

public interface IOrderAuthorizationService
{
    Task<bool> IsAuthorizedForOrderAsync(int orderId, ClaimsPrincipal user, CancellationToken ct = default);
}

public interface IComplaintRepository
{
    Task AddAsync(ComplaintRecord record, CancellationToken ct = default);
    Task UpdateClassificationAsync(Guid complaintId, string category, double confidence, CancellationToken ct = default);
    ComplaintRecord? Get(Guid complaintId);
}

public sealed class InMemoryComplaintRepository : IComplaintRepository
{
    private readonly Dictionary<Guid, ComplaintRecord> _records = [];
    private readonly object _lock = new();

    public Task AddAsync(ComplaintRecord record, CancellationToken ct = default)
    {
        lock (_lock) _records[record.ComplaintId] = record;
        return Task.CompletedTask;
    }

    public Task UpdateClassificationAsync(Guid complaintId, string category, double confidence, CancellationToken ct = default)
    {
        lock (_lock)
        {
            if (_records.TryGetValue(complaintId, out var existing))
            {
                _records[complaintId] = existing with
                {
                    ClassificationCategory = category,
                    ClassificationConfidence = confidence
                };
            }
        }
        return Task.CompletedTask;
    }

    public ComplaintRecord? Get(Guid complaintId)
    {
        lock (_lock) return _records.TryGetValue(complaintId, out var r) ? r : null;
    }
}

public sealed class ComplaintClassificationQueue
{
    private readonly Channel<ClassificationJob> _channel = Channel.CreateUnbounded<ClassificationJob>();
    public ChannelReader<ClassificationJob> Reader => _channel.Reader;
    public ValueTask EnqueueAsync(ClassificationJob job, CancellationToken ct = default)
        => _channel.Writer.WriteAsync(job, ct);
}

public sealed class ComplaintClassificationBackgroundWorker(
    ComplaintClassificationQueue queue,
    IComplaintRepository repository,
    IAiClient aiClient,
    ILogger<ComplaintClassificationBackgroundWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                var res = await aiClient.ClassifyComplaintAsync(job.SanitizedText, stoppingToken);
                if (res.IsSuccess && res.Value is not null)
                {
                    await repository.UpdateClassificationAsync(
                        job.ComplaintId, res.Value.Category, res.Value.Confidence, stoppingToken);
                }
                else
                {
                    // Invisible fallback to Other when model is disabled/failing
                    await repository.UpdateClassificationAsync(
                        job.ComplaintId, "Other", 0.0, stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Background classification failed invisibly for {ComplaintId}", job.ComplaintId);
            }
        }
    }
}

[ApiController]
[Route("api/v1/orders/{id:int}/complaints")]
[Authorize]
public sealed class OrderComplaintsController(
    IOrderAuthorizationService orderAuth,
    IComplaintRepository repository,
    ComplaintClassificationQueue classificationQueue) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Submit(
        [FromRoute] int id,
        [FromBody] ComplaintSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            return BadRequest(new { error = "Complaint text is required." });
        }

        if (!await orderAuth.IsAuthorizedForOrderAsync(id, User, cancellationToken))
        {
            return Forbid();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "user";
        var record = new ComplaintRecord(
            ComplaintId: Guid.NewGuid(),
            OrderId: id,
            CustomerUserId: userId,
            Text: request.Text,
            ClassificationCategory: null,
            ClassificationConfidence: null,
            CreatedAtUtc: DateTimeOffset.UtcNow
        );

        // Stored and 201 returned before AI model is contacted
        await repository.AddAsync(record, cancellationToken);

        var sanitizedForAi = ComplaintClassifierRules.StripPersonalData(request.Text);
        await classificationQueue.EnqueueAsync(new ClassificationJob(record.ComplaintId, sanitizedForAi), cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new
        {
            record.ComplaintId,
            record.OrderId,
            record.CreatedAtUtc
        });
    }
}

using System.Security.Claims;
using Day20MiniProject.Domain;
using Day20MiniProject.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Day20MiniProject.Endpoints;

public sealed record PlaceOrderRequest(decimal TotalEtb);
public sealed record ComplaintRequest(string Text);

public static class PlatformEndpoints
{
    public static void MapPlatformEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health/live", () => Results.Ok(new { status = "alive", date = "2026-12-14" }))
            .AllowAnonymous();

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready")
        }).AllowAnonymous();

        app.MapGet("/api/v1/orders", async (IOrderStore store, CancellationToken ct) =>
        {
            var orders = await store.ListAsync(ct);
            var dtos = orders.Select(o => new { o.OrderId, o.Status, o.TotalEtb });
            return Results.Ok(dtos);
        }).RequireAuthorization();

        app.MapGet("/api/v1/orders/{id:int}", async (int id, ClaimsPrincipal user, IOrderStore store, CancellationToken ct) =>
        {
            var order = await store.GetAsync(id, ct);
            if (order is null) return Results.NotFound();

            var callerId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub") ?? string.Empty;
            if (!string.Equals(callerId, order.OwnerUserId, StringComparison.Ordinal) && !user.IsInRole("Admin"))
            {
                return Results.Forbid();
            }

            return Results.Ok(new { order.OrderId, order.Status, order.TotalEtb, order.CreatedAtUtc });
        }).RequireAuthorization();

        app.MapPost("/api/v1/orders", async (
            PlaceOrderRequest req,
            ClaimsPrincipal user,
            IOrderStore store,
            IOrderEventSink sink,
            CancellationToken ct) =>
        {
            var ownerId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub") ?? "customer-1";
            var now = DateTimeOffset.UtcNow;
            var order = await store.CreateAsync(ownerId, req.TotalEtb, now, ct);

            if (sink is FiveStepOrderEventSink fiveStep)
            {
                fiveStep.RecordPersisted();
            }

            var evt = new OrderPlacedEvent(order.OrderId, ownerId, order.TotalEtb, now);
            await sink.OnOrderPlacedAsync(evt, ct);
            await sink.OnEmailQueuedAsync(evt, ct);
            await sink.OnSmsQueuedAsync(evt, ct);
            await sink.OnHubStatusPushedAsync(new OrderStatusChangeDto(order.OrderId, "Pending", order.Status, now), ct);

            return Results.Created($"/api/v1/orders/{order.OrderId}", new
            {
                order.OrderId,
                order.Status,
                order.TotalEtb,
                stepsCompleted = sink.FiveStepCount
            });
        }).RequireAuthorization();

        app.MapPost("/api/v1/orders/{id:int}/complaints", (int id, ComplaintRequest req) =>
        {
            if (string.IsNullOrWhiteSpace(req.Text))
            {
                return Results.BadRequest(new { error = "Complaint text is required." });
            }

            var record = new ComplaintRecord(Guid.NewGuid(), id, req.Text.Trim(), "Other", DateTimeOffset.UtcNow);
            return Results.Created($"/api/v1/orders/{id}/complaints/{record.ComplaintId}", new
            {
                record.ComplaintId,
                record.OrderId,
                record.Category,
                record.CreatedAtUtc
            });
        }).RequireAuthorization();
    }
}

using System.Security.Claims;
using Day16MiniProject.Contracts;
using Microsoft.AspNetCore.Authorization;

namespace Day16MiniProject.Authorization;

public sealed class OrderResourceAccessRequirement : IAuthorizationRequirement;

public sealed class OrderResourceAuthorizationHandler
    : AuthorizationHandler<OrderResourceAccessRequirement, OrderSummaryRecord>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderResourceAccessRequirement requirement,
        OrderSummaryRecord resource)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue("sub");

        if (!string.IsNullOrWhiteSpace(userId) &&
            (string.Equals(userId, resource.OwnerUserId, StringComparison.Ordinal) ||
             context.User.IsInRole("Admin")))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public interface IOrderReadService
{
    Task<OrderSummaryRecord?> GetOrderAsync(int orderId, CancellationToken cancellationToken = default);
}

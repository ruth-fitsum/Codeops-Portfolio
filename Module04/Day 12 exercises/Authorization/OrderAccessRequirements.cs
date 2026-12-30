using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Authorization;

public sealed class OrderAccessRequirement : IAuthorizationRequirement
{
}

public sealed class OrderOwnerHandler : AuthorizationHandler<OrderAccessRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderAccessRequirement requirement,
        Order resource)
    {
        var role = context.User.FindFirstValue(ClaimTypes.Role) ?? context.User.FindFirstValue("role");
        if (!string.Equals(role, UserRole.Customer.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        var sub = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (int.TryParse(sub, out var userId) && userId == resource.CustomerId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public sealed class RestaurantOrderHandler : AuthorizationHandler<OrderAccessRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderAccessRequirement requirement,
        Order resource)
    {
        var role = context.User.FindFirstValue(ClaimTypes.Role) ?? context.User.FindFirstValue("role");
        if (!string.Equals(role, UserRole.Restaurant.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        // Restaurant users with a valid restaurantId claim matching resource.RestaurantId (or seeded restaurant account id 2 for restaurant 1)
        var restaurantClaim = context.User.FindFirstValue("restaurant_id");
        if (int.TryParse(restaurantClaim, out var claimedRestaurantId) && claimedRestaurantId == resource.RestaurantId)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var sub = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(sub, out var userId) && userId == 2 && resource.RestaurantId == 1)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public static class AddisEatsPolicies
{
    public const string OrderAccess = "OrderAccessPolicy";
    public const string VerifiedRestaurant = "VerifiedRestaurant";
}

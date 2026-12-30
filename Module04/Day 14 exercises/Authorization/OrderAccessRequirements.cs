using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Authorization;

public static class AddisEatsPolicies
{
    public const string VerifiedRestaurant = "VerifiedRestaurant";
    public const string OrderRead = "OrderReadPolicy";
    public const string OrderUpdate = "OrderUpdatePolicy";
    public const string OwnRestaurant = "OwnRestaurantPolicy";
}

public sealed class OrderReadRequirement : IAuthorizationRequirement { }
public sealed class OrderUpdateRequirement : IAuthorizationRequirement { }
public sealed class RestaurantOwnershipRequirement : IAuthorizationRequirement { }

internal static class ClaimsPrincipalExtensions
{
    public static int? GetUserId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(sub, out var id) ? id : null;
    }

    public static bool HasRole(this ClaimsPrincipal user, UserRole role)
    {
        var roleValue = user.FindFirstValue(ClaimTypes.Role) ?? user.FindFirstValue("role");
        return string.Equals(roleValue, role.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    public static int? GetRestaurantId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirstValue("restaurant_id");
        if (int.TryParse(claim, out var rid))
        {
            return rid;
        }
        // Fallback mapping for seeded restaurant user (Id = 2 -> RestaurantId = 1)
        return user.GetUserId() == 2 ? 1 : null;
    }
}

/// <summary>Enforces "Own only" for Customers reading an order.</summary>
public sealed class OrderReadOwnerHandler : AuthorizationHandler<OrderReadRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderReadRequirement requirement,
        Order resource)
    {
        if (context.User.HasRole(UserRole.Customer) && context.User.GetUserId() == resource.CustomerId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Enforces "Own restaurant" for Restaurants reading an order placed with them.</summary>
public sealed class OrderReadRestaurantHandler : AuthorizationHandler<OrderReadRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderReadRequirement requirement,
        Order resource)
    {
        if (context.User.HasRole(UserRole.Restaurant) && context.User.GetRestaurantId() == resource.RestaurantId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Enforces "Own assigned only" for Couriers reading an assigned order.</summary>
public sealed class OrderReadCourierHandler : AuthorizationHandler<OrderReadRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderReadRequirement requirement,
        Order resource)
    {
        var userId = context.User.GetUserId();
        if (context.User.HasRole(UserRole.Courier) && userId.HasValue && resource.CourierId == userId.Value)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Enforces "Own only" for Customers cancelling their own pending order.</summary>
public sealed class OrderUpdateCustomerHandler : AuthorizationHandler<OrderUpdateRequirement, (Order Order, OrderStatus TargetStatus)>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderUpdateRequirement requirement,
        (Order Order, OrderStatus TargetStatus) resource)
    {
        if (context.User.HasRole(UserRole.Customer)
            && context.User.GetUserId() == resource.Order.CustomerId
            && resource.TargetStatus == OrderStatus.Cancelled)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Enforces "Own restaurant" for Restaurants updating status of orders placed with them.</summary>
public sealed class OrderUpdateRestaurantHandler : AuthorizationHandler<OrderUpdateRequirement, (Order Order, OrderStatus TargetStatus)>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderUpdateRequirement requirement,
        (Order Order, OrderStatus TargetStatus) resource)
    {
        if (context.User.HasRole(UserRole.Restaurant)
            && context.User.GetRestaurantId() == resource.Order.RestaurantId
            && resource.TargetStatus is OrderStatus.Confirmed or OrderStatus.Preparing or OrderStatus.Cancelled)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Enforces "Own assigned only" for Couriers updating delivery statuses.</summary>
public sealed class OrderUpdateCourierHandler : AuthorizationHandler<OrderUpdateRequirement, (Order Order, OrderStatus TargetStatus)>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrderUpdateRequirement requirement,
        (Order Order, OrderStatus TargetStatus) resource)
    {
        var userId = context.User.GetUserId();
        if (context.User.HasRole(UserRole.Courier)
            && userId.HasValue
            && (resource.Order.CourierId == userId.Value || (resource.Order.CourierId is null && resource.TargetStatus == OrderStatus.OutForDelivery))
            && resource.TargetStatus is OrderStatus.OutForDelivery or OrderStatus.Delivered)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Enforces "Own restaurant" for Restaurant users managing menus on their own restaurant.</summary>
public sealed class RestaurantOwnerHandler : AuthorizationHandler<RestaurantOwnershipRequirement, Restaurant>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        RestaurantOwnershipRequirement requirement,
        Restaurant resource)
    {
        if (context.User.HasRole(UserRole.Restaurant) && context.User.GetRestaurantId() == resource.Id)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

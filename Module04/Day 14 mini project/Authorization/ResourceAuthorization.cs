using Microsoft.AspNetCore.Authorization;

namespace Day14UploadStorage.Authorization;

public sealed record MenuItemRecord(
    Guid Id,
    string OwnerUserId,
    string? PhotoStorageKey,
    string? PhotoDisplayName,
    string? PhotoContentType);

public sealed record DeliveryRecord(
    Guid Id,
    string CustomerUserId,
    string CourierUserId,
    string? ConfirmationStorageKey,
    string? ConfirmationDisplayName,
    string? ConfirmationContentType);

public sealed class MenuPhotoAccessRequirement : IAuthorizationRequirement
{
    public bool RequireWrite { get; init; }
}

public sealed class DeliveryConfirmationAccessRequirement : IAuthorizationRequirement
{
    public bool RequireWrite { get; init; }
}

public sealed class MenuPhotoAuthorizationHandler
    : AuthorizationHandler<MenuPhotoAccessRequirement, MenuItemRecord>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MenuPhotoAccessRequirement requirement,
        MenuItemRecord resource)
    {
        if (!requirement.RequireWrite)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var userId = context.User.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(userId) &&
            (userId == resource.OwnerUserId || context.User.IsInRole("Admin")))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public sealed class DeliveryConfirmationAuthorizationHandler
    : AuthorizationHandler<DeliveryConfirmationAccessRequirement, DeliveryRecord>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        DeliveryConfirmationAccessRequirement requirement,
        DeliveryRecord resource)
    {
        var userId = context.User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Task.CompletedTask;
        }

        if (requirement.RequireWrite)
        {
            if (userId == resource.CourierUserId || context.User.IsInRole("Admin"))
            {
                context.Succeed(requirement);
            }
        }
        else
        {
            if (userId == resource.CustomerUserId ||
                userId == resource.CourierUserId ||
                context.User.IsInRole("Admin"))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}

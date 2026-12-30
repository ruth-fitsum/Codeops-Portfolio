using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicScheduling.Api.Common;

public sealed record Error(string Code, string Message);

public static class Errors
{
    public static readonly Error Validation = new("ERR_VALIDATION", "Invalid request input.");
    public static readonly Error Unauthorized = new("ERR_UNAUTHORIZED", "Authentication is required.");
    public static readonly Error Forbidden = new("ERR_FORBIDDEN", "Caller is not authorized for this resource or action.");
    public static readonly Error NotFound = new("ERR_NOT_FOUND", "Resource was not found.");
    public static readonly Error Conflict = new("ERR_CONFLICT", "Operation conflicts with current state or concurrency token.");
}

public sealed record Result<T>(bool IsSuccess, T? Value, Error? Error)
{
    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(Error error) => new(false, default, error);
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record ApiErrorPayload(string Code, string Message, string TraceId);

public static class ClaimsPrincipalExtensions
{
    public static int GetCallerUserId(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public static string GetCallerRole(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
}

// Ownership & assignment authorization requirement for "own" or "assigned" cells
public sealed record ResourceOwnershipRequirement(string ResourceKind, int? OwnerUserId, bool AllowClinicStaff = false) : IAuthorizationRequirement;

public sealed class ResourceOwnershipAuthorizationHandler : AuthorizationHandler<ResourceOwnershipRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ResourceOwnershipRequirement requirement)
    {
        var role = context.User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var userId = context.User.GetCallerUserId();

        if (userId <= 0 || string.IsNullOrWhiteSpace(role))
        {
            return Task.CompletedTask;
        }

        var isStaff = string.Equals(role, "Nurse", StringComparison.Ordinal) ||
                      string.Equals(role, "Doctor", StringComparison.Ordinal);

        if (requirement.AllowClinicStaff && isStaff)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        if (requirement.OwnerUserId.HasValue && requirement.OwnerUserId.Value == userId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

public static class ResultExtensions
{
    // Always returns Forbid() rather than Unauthorized() for permission failures
    public static IActionResult ToResponse<T>(this Result<T> result, ControllerBase controller, Func<T, IActionResult>? onSuccess = null)
    {
        if (result.IsSuccess)
        {
            return onSuccess is not null ? onSuccess(result.Value!) : controller.Ok(result.Value);
        }

        var error = result.Error ?? Errors.Validation;
        var traceId = controller.HttpContext.TraceIdentifier;
        var payload = new ApiErrorPayload(error.Code, error.Message, traceId);

        return error.Code switch
        {
            "ERR_VALIDATION" => controller.BadRequest(payload),
            "ERR_UNAUTHORIZED" => controller.Unauthorized(payload),
            "ERR_FORBIDDEN" => controller.Forbid(),
            "ERR_NOT_FOUND" => controller.NotFound(payload),
            "ERR_CONFLICT" => controller.Conflict(payload),
            _ => controller.BadRequest(payload)
        };
    }

    public static IActionResult ToCreatedResponse<T>(this Result<T> result, ControllerBase controller, string location)
        => result.ToResponse(controller, v => controller.Created(location, v));
}

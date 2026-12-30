using ClinicScheduling.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ClinicScheduling.Api.Common;

public sealed record Error(string Code, string Message);

public static class Errors
{
    public static readonly Error Validation = new("ERR_VALIDATION", "Validation failed.");
    public static readonly Error Unauthorized = new("ERR_UNAUTHORIZED", "Authentication required.");
    public static readonly Error Forbidden = new("ERR_FORBIDDEN", "Access is forbidden.");
    public static readonly Error NotFound = new("ERR_NOT_FOUND", "Requested resource was not found.");
    public static readonly Error Conflict = new("ERR_CONFLICT", "State or concurrency conflict occurred.");
}

public sealed record Result<T>(bool IsSuccess, T? Value, Error? Error)
{
    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(Error error) => new(false, default, error);
}

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount
);

public sealed record ApiErrorPayload(
    string Code,
    string Message,
    string TraceId
);

public static class ResultExtensions
{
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
            "ERR_FORBIDDEN" => new ObjectResult(payload) { StatusCode = StatusCodes.Status403Forbidden },
            "ERR_NOT_FOUND" => controller.NotFound(payload),
            "ERR_CONFLICT" => controller.Conflict(payload),
            _ => controller.BadRequest(payload)
        };
    }

    public static IActionResult ToCreatedResponse<T>(this Result<T> result, ControllerBase controller, string location)
    {
        return result.ToResponse(controller, value => controller.Created(location, value));
    }
}

public static class AppointmentWorkflow
{
    public enum AppointmentState
    {
        Booked,
        CheckedIn,
        Triaged,
        Completed,
        Cancelled
    }

    public static Result<AppointmentState> Transition(AppointmentState current, AppointmentState next, string actorRole)
    {
        return (current, next, actorRole) switch
        {
            (AppointmentState.Booked, AppointmentState.CheckedIn, "Nurse" or "Doctor") => Result<AppointmentState>.Success(AppointmentState.CheckedIn),
            (AppointmentState.Booked, AppointmentState.Cancelled, "Patient" or "Nurse" or "Doctor") => Result<AppointmentState>.Success(AppointmentState.Cancelled),
            (AppointmentState.CheckedIn, AppointmentState.Triaged, "Nurse") => Result<AppointmentState>.Success(AppointmentState.Triaged),
            (AppointmentState.CheckedIn, AppointmentState.Cancelled, "Nurse" or "Doctor") => Result<AppointmentState>.Success(AppointmentState.Cancelled),
            (AppointmentState.Triaged, AppointmentState.Completed, "Doctor") => Result<AppointmentState>.Success(AppointmentState.Completed),
            _ => Result<AppointmentState>.Failure(Errors.Conflict)
        };
    }
}

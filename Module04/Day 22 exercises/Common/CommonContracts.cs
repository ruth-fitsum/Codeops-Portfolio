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

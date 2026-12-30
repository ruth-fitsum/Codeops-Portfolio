namespace AddisEats.Api.DTOs;

/// <summary>A safe business failure returned by an application service.</summary>
/// <param name="Code">Stable error code; example ORDER_NOT_FOUND.</param>
/// <param name="Message">Safe explanation; example The requested order was not found.</param>
public sealed record Error(string Code, string Message);

/// <summary>Wraps either a successful service value or a business error.</summary>
/// <typeparam name="T">The service result value type.</typeparam>
/// <param name="Value">Successful value; example a restaurant or order entity.</param>
/// <param name="Error">Failure details; example ORDER_NOT_FOUND.</param>
public sealed record Result<T>(T? Value, Error? Error)
{
    public bool IsSuccess => Error is null;
    public static Result<T> Success(T value) => new(value, null);
    public static Result<T> Failure(string code, string message) => new(default, new Error(code, message));
}

using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.DTOs;
/// <summary>Standardized error response with a machine-readable code and correlation identifier.</summary>
public sealed class ApiProblemDetails : ProblemDetails
{
    /// <summary>Stable error code; example ORDER_NOT_FOUND.</summary>
    public string Code { get; set; } = "INTERNAL_ERROR";

    /// <summary>Request correlation identifier; example day10-mini-project-001.</summary>
    public string TraceId { get; set; } = "";

    /// <summary>Validation errors by field; example customerMobile contains a mobile-format message.</summary>
    public IDictionary<string, string[]> Errors { get; set; } = new Dictionary<string, string[]>();
}
public static class ApiProblem
{
    public static ApiProblemDetails Create(HttpContext context, int status, string code, string title, string detail,
        IDictionary<string, string[]>? errors = null) => new()
    {
        Type = "about:blank", Status = status, Code = code, TraceId = context.TraceIdentifier,
        Title = title, Detail = detail, Instance = context.Request.Path,
        Errors = errors ?? new Dictionary<string, string[]>()
    };
    public static ObjectResult Result(HttpContext context, int status, string code, string title, string detail,
        IDictionary<string, string[]>? errors = null) => new(Create(context, status, code, title, detail, errors)) { StatusCode = status };
}

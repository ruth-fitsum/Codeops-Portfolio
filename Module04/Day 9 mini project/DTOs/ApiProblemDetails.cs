using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.DTOs;
public sealed class ApiProblemDetails : ProblemDetails
{
    public string Code { get; set; } = "INTERNAL_ERROR";
    public string TraceId { get; set; } = "";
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

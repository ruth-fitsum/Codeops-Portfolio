using Microsoft.AspNetCore.Mvc;
namespace AddisEats.Api.DTOs;
public sealed class ApiProblemDetails : ProblemDetails
{
    public string Code { get; set; } = "INTERNAL_ERROR";
}
public static class ApiProblem
{
    public static ApiProblemDetails Create(HttpContext context, int status, string code, string title, string detail)
    {
        return new ApiProblemDetails
        {
            Type = "about:blank",
            Status = status,
            Code = code,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };
    }
    public static ObjectResult Result(HttpContext context, int status, string code, string title, string detail)
    {
        return new ObjectResult(Create(context, status, code, title, detail)) { StatusCode = status };
    }
}

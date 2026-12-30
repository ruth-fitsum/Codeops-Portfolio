using System.Reflection;
using AddisEats.Api.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
namespace AddisEats.Api.Filters;
public sealed class RejectUnknownQueryParametersFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var parameter in context.ActionDescriptor.Parameters.OfType<ControllerParameterDescriptor>())
        {
            var fromQuery = parameter.ParameterInfo.GetCustomAttribute<FromQueryAttribute>();
            if (fromQuery is null) continue;
            var type = parameter.ParameterInfo.ParameterType;
            var simple = type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal)
                || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(Guid);
            if (simple) { allowed.Add(fromQuery.Name ?? parameter.ParameterName); continue; }
            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
                if (property.CanRead && property.CanWrite)
                {
                    var attribute = property.GetCustomAttribute<FromQueryAttribute>();
                    allowed.Add(attribute?.Name ?? property.Name);
                }
        }
        var unknown = context.HttpContext.Request.Query.Keys
            .Where(key => !allowed.Contains(key)).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(key => key, StringComparer.OrdinalIgnoreCase).ToArray();
        if (unknown.Length > 0)
        {
            context.Result = ApiProblem.Result(context.HttpContext, 400, "UNKNOWN_QUERY_PARAMETER",
                "Unknown query parameter", $"Unsupported query parameter(s): {string.Join(", ", unknown)}.");
            return;
        }
        await next();
    }
}

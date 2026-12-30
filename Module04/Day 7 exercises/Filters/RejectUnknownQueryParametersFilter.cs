using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Filters;

/// <summary>
/// Rejects query-string keys that are not declared by the selected action.
/// Complex [FromQuery] objects contribute their public property names.
/// </summary>
public sealed class RejectUnknownQueryParametersFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var allowedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var parameter in context.ActionDescriptor.Parameters
                     .OfType<ControllerParameterDescriptor>())
        {
            var fromQuery = parameter.ParameterInfo.GetCustomAttribute<FromQueryAttribute>();
            if (fromQuery is null)
            {
                continue;
            }

            var parameterType = parameter.ParameterInfo.ParameterType;
            var isSimple = parameterType.IsPrimitive
                           || parameterType.IsEnum
                           || parameterType == typeof(string)
                           || parameterType == typeof(decimal)
                           || parameterType == typeof(DateTime)
                           || parameterType == typeof(DateTimeOffset)
                           || parameterType == typeof(Guid);

            if (isSimple)
            {
                allowedNames.Add(fromQuery.Name ?? parameter.ParameterName);
                continue;
            }

            foreach (var property in parameterType.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (!property.CanRead || !property.CanWrite)
                {
                    continue;
                }

                var propertyQuery = property.GetCustomAttribute<FromQueryAttribute>();
                allowedNames.Add(propertyQuery?.Name ?? property.Name);
            }
        }

        var unknownNames = context.HttpContext.Request.Query.Keys
            .Where(key => !allowedNames.Contains(key))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (unknownNames.Length > 0)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Unknown query parameter",
                Detail = $"The following query parameter(s) are not supported: {string.Join(", ", unknownNames)}.",
                Instance = context.HttpContext.Request.Path.ToString()
            };
            problem.Extensions["code"] = "UNKNOWN_QUERY_PARAMETER";

            context.Result = new BadRequestObjectResult(problem);
            return;
        }

        await next();
    }
}

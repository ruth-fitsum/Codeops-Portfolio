using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Filters;

/// <summary>Audits MVC action execution without writing request values that may contain personal data or credentials.</summary>
public sealed class AuditActionFilter : IAsyncActionFilter
{
    private readonly ILogger<AuditActionFilter> _logger;

    public AuditActionFilter(ILogger<AuditActionFilter> logger) => _logger = logger;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var actionName = context.ActionDescriptor.DisplayName
            ?? context.ActionDescriptor.RouteValues["action"]
            ?? "UnknownAction";
        var argumentNames = string.Join(", ", context.ActionArguments.Select(pair =>
            $"{pair.Key}:{pair.Value?.GetType().Name ?? "null"}"));

        _logger.LogInformation(
            "AUDIT action {ActionName}; bound argument names and types: {ArgumentMetadata}; CorrelationId: {CorrelationId}",
            actionName, argumentNames, context.HttpContext.TraceIdentifier);

        await next();
    }
}

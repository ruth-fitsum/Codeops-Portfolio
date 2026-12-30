using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Filters;

public sealed class AuditActionFilter : IAsyncActionFilter
{
    private readonly ILogger<AuditActionFilter> _logger;

    public AuditActionFilter(ILogger<AuditActionFilter> logger) => _logger = logger;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var actionName = context.ActionDescriptor.DisplayName ?? context.ActionDescriptor.RouteValues["action"] ?? "UnknownAction";
        var arguments = string.Join(", ", context.ActionArguments.Select(pair => $"{pair.Key}={pair.Value ?? "<null>"}"));
        _logger.LogInformation("AUDIT action {ActionName}; bound arguments: {Arguments}; CorrelationId: {CorrelationId}",
            actionName, arguments, context.HttpContext.TraceIdentifier);
        await next();
    }
}

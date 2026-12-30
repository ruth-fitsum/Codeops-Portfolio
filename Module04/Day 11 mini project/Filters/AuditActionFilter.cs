using System.Collections;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Filters;

/// <summary>Audits MVC actions while avoiding personal or credential data in log output.</summary>
public sealed class AuditActionFilter : IAsyncActionFilter
{
    private readonly ILogger<AuditActionFilter> _logger;

    public AuditActionFilter(ILogger<AuditActionFilter> logger) => _logger = logger;

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var actionName = context.ActionDescriptor.DisplayName
            ?? context.ActionDescriptor.RouteValues["action"]
            ?? "UnknownAction";

        var safeArguments = context.ActionArguments.Select(argument =>
            string.Concat(argument.Key, "=", FormatSafeValue(argument.Key, argument.Value)));

        _logger.LogInformation(
            "AUDIT action {ActionName}; safe bound arguments: {Arguments}; CorrelationId: {CorrelationId}",
            actionName,
            string.Join(", ", safeArguments),
            context.HttpContext.TraceIdentifier);

        await next();
    }

    private static string FormatSafeValue(string argumentName, object? value)
    {
        if (value is null)
        {
            return "<null>";
        }

        if (IsSensitiveName(argumentName))
        {
            return "[REDACTED]";
        }

        var type = value.GetType();
        if (type.IsPrimitive || type.IsEnum || value is decimal or Guid or DateTime or DateTimeOffset)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "<null>";
        }

        if (value is string text)
        {
            return IsSensitiveName(argumentName) ? "[REDACTED]" : $"[string length: {text.Length}]";
        }

        if (value is ICollection collection)
        {
            return string.Concat("[", type.Name, "; ", collection.Count.ToString(CultureInfo.InvariantCulture), " item(s); values omitted]");
        }

        // Do not call arbitrary ToString() or serialize DTOs: they may contain PII or secrets.
        return string.Concat("[", type.Name, "; values omitted]");
    }

    private static bool IsSensitiveName(string name)
    {
        var normalized = name.Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        return normalized.Contains("name", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("mobile", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("phone", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("email", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("address", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("instruction", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("token", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("password", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("apikey", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("secret", StringComparison.OrdinalIgnoreCase);
    }
}

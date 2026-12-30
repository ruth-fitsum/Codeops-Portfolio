using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Day20AuditResilience.Health;

public sealed class HardDependencyReadinessCheck(Func<CancellationToken, Task<bool>> probe) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ready = await probe(cancellationToken);
            return ready
                ? HealthCheckResult.Healthy("Hard dependencies available.")
                : HealthCheckResult.Unhealthy("Hard dependency check returned false.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Hard dependency check threw.", ex);
        }
    }
}

public static class HealthAndOptionsExtensions
{
    public static void AddValidatedOptions<TOptions>(
        this IServiceCollection services,
        string sectionName) where TOptions : class
    {
        services.AddOptions<TOptions>()
            .BindConfiguration(sectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }

    public static void MapSplitHealthEndpoints(this WebApplication app)
    {
        // Liveness: process is up; no external hard-dependency check
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false
        });

        // Readiness: checks only hard dependencies tagged with "ready"
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready")
        });
    }
}

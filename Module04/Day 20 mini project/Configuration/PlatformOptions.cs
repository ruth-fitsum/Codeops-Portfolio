using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;

namespace Day20MiniProject.Configuration;

public sealed class RequiredPlatformOptions
{
    [Required(AllowEmptyStrings = false)]
    public string ServiceName { get; set; } = string.Empty;

    [Range(1, 120)]
    public int AiTimeoutSeconds { get; set; } = 10;

    public bool AiEnabled { get; set; } = false;
}

public static class OptionsRegistrationExtensions
{
    public static IServiceCollection AddPlatformOptions(this IServiceCollection services)
    {
        services.AddOptions<RequiredPlatformOptions>()
            .BindConfiguration("RequiredSettings")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}

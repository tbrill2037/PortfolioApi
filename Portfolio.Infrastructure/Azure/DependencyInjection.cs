using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Portfolio.Infra.Azure;

/// <summary>
/// Provides Azure service registrations for dependency injection.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers Azure SDK services and related configuration options.
    /// </summary>
    public static IServiceCollection AddAzure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<TokenCredential, DefaultAzureCredential>();

        return services;
    }
}

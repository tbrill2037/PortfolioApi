using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Infra;

namespace Portfolio.IntegrationTests.Infrastructure;

public sealed class ApiDependencyInjectionTests
{
    [Fact]
    public void AddApiInfrastructure_ResolvesEmailServices()
    {
        // Arrange
        var services = new ServiceCollection();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "test-signing-key-that-is-at-least-32-characters-long",
                    ["Jwt:Issuer"] = "Portfolio.IntegrationTests",
                    ["Jwt:Audience"] = "Portfolio.IntegrationTests",
                    ["Jwt:ExpiryMinutes"] = "60",

                    ["Database:Database"] = "PortfolioTestDb",
                    ["Database:Server"] = "localhost",
                    ["Database:UserId"] = "test-user",
                    ["Database:Password"] = "test-password",

                    ["AWS:Enabled"] = "true",
                    ["Azure:Enabled"] = "false",

                    ["Email:Processing:ApplicationMaxEmailsPerSecond"] = "1",
                    ["Email:Processing:ApplicationRateLimitQueueLimit"] = "10",
                    ["Email:Processing:MaxOutboxRetries"] = "3",
                    ["Email:Processing:MaxEmailRetries"] = "3",
                    ["Email:Processing:MaxDLQRetries"] = "3",
                    ["Email:Processing:MaxEventRetries"] = "3",

                    ["AWS:SES:ConfigurationSet"] = "PortfolioTest",
                    ["AWS:SES:EventTopicArn"] = "arn:aws:sns:us-east-1:123456789012:PortfolioTest",
                    ["AWS:SES:MaxEmailsPerSecond"] = "1",
                    ["AWS:SES:RateLimitQueueLimit"] = "10",
                    ["AWS:SES:LowQuotaThreshold"] = "10",
                }
            )
            .Build();

        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);

        // Act
        services.AddApiInfrastructure(configuration);

        // Assert
        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
        );
    }
}

using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Portfolio.Application.Common.Interfaces;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Interfaces.Messaging;
using Portfolio.Application.Common.Interfaces.Monitoring;
using Portfolio.Application.Common.Interfaces.Security;
using Portfolio.Domain.Repositories.Command.Base;
using Portfolio.Domain.Repositories.Query.Base;
using Portfolio.Infra.AWS;
using Portfolio.Infra.Azure;
using Portfolio.Infra.Configuration;
using Portfolio.Infra.Configuration.Security;
using Portfolio.Infra.Data;
using Portfolio.Infra.Data.Configuration;
using Portfolio.Infra.Email;
using Portfolio.Infra.Identity;
using Portfolio.Infra.Repository.Command.Base;
using Portfolio.Infra.Repository.Email;
using Portfolio.Infra.Repository.Monitoring;
using Portfolio.Infra.Repository.Query.Base;
using Portfolio.Infra.Services;
using Portfolio.Infra.Services.Messaging;
using Portfolio.Infra.Services.Metrics;
using Portfolio.Infra.Services.Monitoring;
using Portfolio.Infra.Services.Security;

namespace Portfolio.Infra;

/// <summary>
/// Registers database configuration and infrastructure services.
/// </summary>
/// <param name="services">The service collection.</param>
/// <param name="configuration">The application configuration.</param>
/// <returns>The service collection for chaining.</returns>
public static class DependencyInjection
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        // Add and validate database options on startup
        services
            .AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .Validate(
                options =>
                    !string.IsNullOrWhiteSpace(options.Server)
                    && !string.IsNullOrWhiteSpace(options.Database)
                    && !string.IsNullOrWhiteSpace(options.UserId),
                "Database connection settings are not fully configured."
            )
            .ValidateOnStart();

        // Register the Postgres connection string factory with dependency injection
        services.AddSingleton<PostgresConnectionStringFactory>();

        // Register the ApplicationDbContext with dependency injection and configure EF Core to use PostgreSQL
        services.AddDbContext<ApplicationDbContext>(
            (serviceProvider, options) =>
            {
                var connectionFactory = serviceProvider.GetRequiredService<PostgresConnectionStringFactory>();

                options.UseNpgsql(connectionFactory.Create(), npgSqlOptions =>
                {
                    npgSqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);

                    npgSqlOptions.EnableRetryOnFailure();
                });
            }
        );

        return services;
    }

    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        // Add repositories for dependency injection
        services.AddScoped(typeof(IQueryRepository<>), typeof(QueryRepository<>));
        services.AddScoped(typeof(ICommandRepository<>), typeof(CommandRepository<>));

        // Email repositories
        services.AddScoped<IEmailRepository, EmailRepository>();
        services.AddScoped<IEmailCooldownRepository, EmailCooldownRepository>();
        services.AddScoped<IEmailSuppressionRepository, EmailSuppressionRepository>();
        services.AddScoped<IEmailConsentRepository, EmailConsentRepository>();
        services.AddScoped<IEmailMarketingEligibilityRepository, EmailMarketingEligibilityRepository>();
        services.AddScoped<IEmailEventRepository, EmailEventRepository>();
        services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();
        services.AddScoped<IEmailDeadLetterRepository, EmailDeadLetterRepository>();

        // Monitoring repositories
        services.AddScoped<IMonitoringMetricsRepository, MonitoringMetricsRepository>();

        return services;
    }

    public static IServiceCollection AddApiCors(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure CORS policy for the API based on allowed origins from configuration
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        services.AddCors(options =>
        {
            options.AddPolicy("CorsPolicy", builder =>
            {
                builder.WithOrigins(allowedOrigins).WithMethods("GET").WithMethods("POST").WithHeaders("Content-Type");
            });
        });

        return services;
    }

    public static IServiceCollection AddIdentity(this IServiceCollection services)
    {
        services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.Configure<IdentityOptions>(options =>
        {
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.AllowedForNewUsers = true;

            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            options.Password.RequiredLength = 6;
            options.Password.RequiredUniqueChars = 1;

            options.SignIn.RequireConfirmedEmail = false;
            options.SignIn.RequireConfirmedPhoneNumber = false;

            options.User.RequireUniqueEmail = true;
        });

        services.AddScoped<IIdentityService, IdentityService>();

        return services;
    }

    public static IServiceCollection AddJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt key is missing.");
        var issuer = configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt issuer is missing.");
        var audience = configuration["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt audience is missing.");
        var expiryMinutes = int.Parse(configuration["Jwt:ExpiryMinutes"] ?? "60");

        services.AddSingleton<ITokenGenerator>(new TokenGenerator(key, issuer, audience, expiryMinutes));

        services
            .AddAuthentication(x =>
            {
                x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                x.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(x =>
            {
                x.RequireHttpsMetadata = false;
                x.SaveToken = true;
                x.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidAudience = audience,
                    ValidIssuer = issuer,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    ClockSkew = TimeSpan.FromMinutes(expiryMinutes),
                };
            });

        return services;
    }

    public static IServiceCollection AddCloudProvider(this IServiceCollection services, IConfiguration configuration)
    {
        var awsEnabled = configuration.GetValue<bool>("AWS:Enabled");
        var azureEnabled = configuration.GetValue<bool>("Azure:Enabled");

        if (awsEnabled == azureEnabled)
            throw new InvalidOperationException(
                "Exactly one cloud provider must be enabled. Please check the configuration settings for AWS and Azure."
            );

        if (awsEnabled)
            services.AddAws(configuration);
        else if (azureEnabled)
            services.AddAzure(configuration);

        return services;
    }

    public static IServiceCollection AddCloudflare(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<TurnstileOptions>()
            .Bind(configuration.GetSection($"{CloudflareOptions.SectionName}:{TurnstileOptions.SectionName}"))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.SecretKey),
                "Cloudflare Turnstile secret key is not configured."
            )
            .Validate(
                options =>
                    Uri.TryCreate(options.VerificationSite, UriKind.Absolute, out var uri)
                    && uri.Scheme == Uri.UriSchemeHttps,
                "Cloudflare Turnstile verification site must be a valid HTTPS URL."
            )
            .Validate(
                options =>
                    options.AllowedHostnames is { Length: > 0 }
                    && options.AllowedHostnames.All(hostname => !string.IsNullOrWhiteSpace(hostname)),
                "Cloudflare Turnstile allowed hostnames are not configured correctly."
            )
            .ValidateOnStart();

        services.AddHttpClient<ITurnstileValidator, TurnstileValidator>();

        return services;
    }

    public static IServiceCollection AddApiMonitoring(this IServiceCollection services)
    {
        services.AddSingleton<IMetricsRecorder, OpenTelemetryMetricsRecorder>();
        services.AddScoped<IMonitoringMetricsRecorder, MonitoringMetricsRecorder>();
        services.AddScoped<IMonitoringMetricsService, MonitoringMetricsService>();

        return services;
    }

    public static IServiceCollection AddApiInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        // Core infrastructure
        services.AddDatabase(configuration);
        services.AddRepositories();
        services.AddIdentity();
        services.AddJwt(configuration);

        // Cloudflare
        services.AddCloudflare(configuration);

        // Cloud provider
        services.AddCloudProvider(configuration);

        // Add monitoring
        services.AddApiMonitoring();

        // Shared infrastructure
        services.AddEmail(configuration);
        services.AddHttpContextAccessor();
        services.AddCommonInfrastructure(configuration);

        services.AddScoped<IClientIpService, ClientIpService>();

        return services;
    }

    public static IServiceCollection AddEmailWorkerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        // Core infrastructure
        services.AddDatabase(configuration);
        services.AddRepositories();

        // Cloud provider
        services.AddCloudProvider(configuration);

        // Shared infrastructure
        services.AddEmail(configuration);
        services.AddCommonInfrastructure(configuration);

        return services;
    }

    public static IServiceCollection AddCommonInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddMemoryCache();

        services.AddOptions<EnvironmentOptions>().Bind(configuration.GetSection(EnvironmentOptions.SectionName));

        services.AddSingleton<ICorrelationIdGenerator, CorrelationIdGenerator>();

        return services;
    }
}

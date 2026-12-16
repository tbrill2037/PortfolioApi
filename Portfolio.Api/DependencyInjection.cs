using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Portfolio.Api.Configuration;
using Portfolio.Infra.Services.Metrics;

namespace Portfolio.Api;

/// <summary>
/// Provides dependency injection and configuration extensions for API services, middleware, rate limiting, OpenAPI, and telemetry.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection ConfigureForwardedHeaders(this IServiceCollection services)
    {
        // Configures support for reverse proxies and load balancers to preserve original request metadata.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto;
        });

        return services;
    }

    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        // Registers API controllers with consistent JSON serialization behavior across endpoints.
        services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                });

        return services;
    }

    public static IServiceCollection AddOpenAPIServices(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment environment)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Info.Title = configuration["Email:FromName"] + " Portfolio API";
                document.Info.Version = "v1";
                document.Info.Description = "Public API supporting the " + configuration["Email:FromName"] + " developer portfolio.";

                var serverUrl = configuration["OpenApi:ServerUrl"];

                if (!string.IsNullOrWhiteSpace(serverUrl))
                {
                    document.Servers =
                    [
                        new OpenApiServer
                        {
                            Url = serverUrl,
                            Description = environment.IsDevelopment()
                                ? "Local development server"
                                : "Production server",
                        },
                    ];
                }

                return Task.CompletedTask;
            });

            options.AddOperationTransformer(async (operation, context, cancellationToken) =>
            {
                if (context.Description.HttpMethod != "POST" ||
                    context.Description.RelativePath != "Auth/Login" ||
                    context.Document is null ||
                    operation.Responses?.TryGetValue("400", out var response) != true ||
                    response?.Content is null)
                {
                    return;
                }

                var problemDetailsSchema = await context.GetOrCreateSchemaAsync(
                    typeof(ProblemDetails),
                    null,
                    cancellationToken);

                var validationProblemDetailsSchema = await context.GetOrCreateSchemaAsync(
                    typeof(ValidationProblemDetails),
                    null,
                    cancellationToken);

                context.Document.AddComponent("ProblemDetails", problemDetailsSchema);
                context.Document.AddComponent("ValidationProblemDetails", validationProblemDetailsSchema);

                response.Content.Clear();

                response.Content["application/problem+json"] = new OpenApiMediaType
                {
                    Schema = new OpenApiSchema
                    {
                        OneOf =
                        [
                            new OpenApiSchemaReference("ProblemDetails", context.Document),
                            new OpenApiSchemaReference("ValidationProblemDetails", context.Document)
                        ]
                    }
                };
            });
        });

        return services;
    }

    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services)
    {
        services.AddOptions<ProblemDetailsConfigurationOptions>()
            .BindConfiguration(ProblemDetailsConfigurationOptions.SectionName)
            .Validate(
                options =>
                    Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp ||
                     uri.Scheme == Uri.UriSchemeHttps),
                    "ProblemDetails:BaseUrl must be a valid absolute HTTP or HTTPS URL.")
            .ValidateOnStart();

        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            };
        });

        return services;
    }

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, cancellationToken) =>
            {
                var httpContext = context.HttpContext;

                var problemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests.",
                    Detail = "The request limit has been exceeded. Please try again later.",
                    Instance = httpContext.Request.Path
                };

                httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                httpContext.Response.ContentType = "application/problem+json";

                var problemDetailsService = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();

                await problemDetailsService.WriteAsync(
                    new ProblemDetailsContext
                    {
                        HttpContext = httpContext,
                        ProblemDetails = problemDetails
                    });
            };

            options.AddPolicy("MonitoringRequestPolicy", httpContext =>
            {
                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";

                return RateLimitPartition.GetFixedWindowLimiter(
                    key,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });

            options.AddPolicy("EmailRequestPolicy", httpContext =>
            {
                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";

                return RateLimitPartition.GetFixedWindowLimiter(
                    key,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 3,
                        Window = TimeSpan.FromMinutes(5),
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });

            options.AddPolicy("AuthPolicy", httpContext =>
            {
                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";

                return RateLimitPartition.GetFixedWindowLimiter(
                    key,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });


            options.AddPolicy("ManagementPolicy", httpContext =>
            {
                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";

                return RateLimitPartition.GetFixedWindowLimiter(
                    key,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 5,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                    });
            });
        });

        return services;
    }

    public static IServiceCollection AddOpenTelemetryInstrumentation(this IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    serviceName: OpenTelemetryMetricsRecorder.ServiceName,
                    serviceVersion: typeof(DependencyInjection).Assembly.GetName().Version?.ToString()))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddConsoleExporter())
            .WithMetrics(metrics => metrics
                .AddMeter(OpenTelemetryMetricsRecorder.MeterName)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddConsoleExporter());

        return services;
    }
}

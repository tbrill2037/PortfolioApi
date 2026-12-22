using Portfolio.Api;
using Portfolio.Api.ExceptionHandling;
using Portfolio.Api.Extensions;
using Portfolio.Application;
using Portfolio.Application.Common.Logging;
using Portfolio.Infra;
using Portfolio.Infra.AWS.Configuration;
using Portfolio.Infra.Extensions;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Exception handling
builder.Services.AddApiProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

if (!builder.Environment.IsDevelopment())
{
    // Load secrets from AWS Secrets Manager into the configuration.
    await SecretInitializer.LoadAsync(builder.Configuration, builder.Configuration["AWS:Secrets:SecretName"]);
}

// ASP.NET Core
builder.Services.ConfigureForwardedHeaders();
builder.Services.AddHealthChecks();
builder.Services.AddOpenAPIServices(builder.Configuration, builder.Environment);
builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);
builder.Services.AddOpenTelemetryInstrumentation();
builder.Services.AddApiControllers();

// Cross-cutting
builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddApiRateLimiting();
builder.Services.AddStructuredLogging(builder.Configuration, WorkerNames.API);

// Application
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddApiInfrastructure(builder.Configuration);

var app = builder.Build();

// Add middleware
app.UseApiMiddleware();

// Map health checks, API controllers, and OpenAPI endpoints.
app.MapHealthChecks("/health");
app.MapControllers();
app.MapOpenApi();

// Configure the Scalar API reference interface.
app.MapScalarApiReference(options =>
{
    options
        .WithTitle("Portfolio API")
        .WithTheme(ScalarTheme.DeepSpace)
        .WithDefaultHttpClient(
            ScalarTarget.CSharp,
            ScalarClient.HttpClient);
});

app.Run();

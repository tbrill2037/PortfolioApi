using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Interfaces.Execution;
using Portfolio.Application.Common.Execution;
using Portfolio.Infra.Configuration;
using Portfolio.Infra.AWS.Configuration;

namespace Portfolio.Infra.AWS.Services.Lambda;

/// <summary>
/// Creates Lambda processing timeouts while accounting for execution buffers.
/// </summary>
public sealed class LambdaExecutionTimeoutProvider(
    IOptions<LambdaOptions> lambdaOptions,
    IOptions<EnvironmentOptions> environmentOptions)
    : IExecutionTimeoutProvider
{
    /// <summary>
    /// Creates a cancellation timeout based on the remaining Lambda execution time.
    /// </summary>
    public ProcessingTimeoutResult? CreateTimeout(TimeSpan remainingTime, TimeSpan buffer)
    {
        if (environmentOptions.Value.IsDevelopment)
            remainingTime = lambdaOptions.Value.DevelopmentFallback;

        if (remainingTime <= buffer)
            return null;

        var processingTimeout = remainingTime - buffer;

        return new ProcessingTimeoutResult(processingTimeout, new CancellationTokenSource(processingTimeout));
    }
}

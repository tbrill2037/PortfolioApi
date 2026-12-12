using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Infra.Email.Configuration;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Provides application-level email rate limiting to control outbound email throughput.
/// </summary>
public sealed class EmailRateLimiter(IOptions<EmailProcessingOptions> options) : IEmailRateLimiter
{
    private readonly RateLimiter _limiter =
        new TokenBucketRateLimiter(
            new TokenBucketRateLimiterOptions
            {
                TokenLimit = options.Value.ApplicationMaxEmailsPerSecond,
                TokensPerPeriod = options.Value.ApplicationMaxEmailsPerSecond,
                ReplenishmentPeriod = TimeSpan.FromSeconds(1),
                AutoReplenishment = true,
                QueueLimit = options.Value.ApplicationRateLimitQueueLimit,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            });

    /// <summary>
    /// Waits until a rate limit token is available before allowing email processing to continue.
    /// </summary>
    public async Task WaitAsync(
        CancellationToken cancellationToken)
    {
        using var lease = await _limiter.AcquireAsync(1, cancellationToken);

        if (!lease.IsAcquired)
            throw new TimeoutException("Email rate limit exceeded.");
    }
}

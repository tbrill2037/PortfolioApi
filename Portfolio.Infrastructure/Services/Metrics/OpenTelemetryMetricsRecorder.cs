using System.Diagnostics.Metrics;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Infra.Services.Metrics;

/// <summary>
/// Records email processing metrics using OpenTelemetry counters.
/// </summary>
public sealed class OpenTelemetryMetricsRecorder : IMetricsRecorder, IDisposable
{
    public const string MeterName = "Portfolio.Application";
    public const string ServiceName = "Portfolio.Api";

    private readonly Meter meter = new(MeterName);

    private readonly Counter<long> emailsQueued;
    private readonly Counter<long> emailsPublished;
    private readonly Counter<long> emailsDispatched;
    private readonly Counter<long> emailsFailed;

    public OpenTelemetryMetricsRecorder()
    {
        emailsQueued = meter.CreateCounter<long>(
            "portfolio.email.queued",
            unit: "{email}",
            description: "Number of emails successfully queued in the database outbox."
        );

        emailsPublished = meter.CreateCounter<long>(
            "portfolio.email.published",
            unit: "{email}",
            description: "Number of emails successfully published to the message queue."
        );

        emailsDispatched = meter.CreateCounter<long>(
            "portfolio.email.dispatched",
            unit: "{email}",
            description: "Number of emails successfully submitted to the email provider."
        );

        emailsFailed = meter.CreateCounter<long>(
            "portfolio.email.failed",
            unit: "{email}",
            description: "Number of emails that reached a terminal processing failure."
        );
    }

    public void EmailQueued() => emailsQueued.Add(1);

    public void EmailPublished() => emailsPublished.Add(1);

    public void EmailDispatched() => emailsDispatched.Add(1);

    public void EmailFailed() => emailsFailed.Add(1);

    public void Dispose() => meter.Dispose();
}

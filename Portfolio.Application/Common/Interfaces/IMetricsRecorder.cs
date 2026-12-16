namespace Portfolio.Application.Common.Interfaces;

/// <summary>
/// Defines operations for recording email processing metrics.
/// </summary>
public interface IMetricsRecorder
{
    void EmailQueued();

    void EmailPublished();

    void EmailDispatched();

    void EmailFailed();
}

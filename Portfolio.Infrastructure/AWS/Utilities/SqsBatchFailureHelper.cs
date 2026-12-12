using Amazon.Lambda.SQSEvents;

namespace Portfolio.Infra.AWS.Utilities;

/// <summary>
/// Provides helper methods for handling SQS batch processing failures.
/// </summary>
public static class SqsBatchFailureHelper
{
    public static void AddFailure(ICollection<SQSBatchResponse.BatchItemFailure> failures, SQSEvent.SQSMessage record)
    {
        failures.Add(new SQSBatchResponse.BatchItemFailure
        {
            ItemIdentifier = record.MessageId,
        });
    }
}

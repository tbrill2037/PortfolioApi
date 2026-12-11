using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Infra.AWS.Configuration;
using System.Text.Json;

namespace Portfolio.Infra.AWS.Messaging;

/// <summary>
/// Notifies the email outbox processor that new messages are available.
/// </summary>
public sealed class SqsOutboxNotifier(IAmazonSQS sqs, IOptions<SqsOptions> options) : IEmailOutboxNotifier
{
    /// <summary>
    /// Sends a notification to the configured outbox queue.
    /// </summary>
    public async Task NotifyAsync(Guid emailId, CancellationToken cancellationToken)
    {
        var request = new SendMessageRequest
        {
            QueueUrl = options.Value.OutboxQueueUrl,
            MessageBody = JsonSerializer.Serialize(new
            {
                EmailId = emailId,
                EventType = "ProcessOutbox"
            })
        };

        await sqs.SendMessageAsync(request, cancellationToken);
    }
}
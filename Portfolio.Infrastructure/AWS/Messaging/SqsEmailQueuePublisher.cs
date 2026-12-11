using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Infra.AWS.Configuration;
using Portfolio.Application.Common.Serialization;
using System.Text.Json;

namespace Portfolio.Infra.AWS.Messaging;

/// <summary>
/// Publishes email messages to an Amazon SQS queue.
/// </summary>
public sealed class SqsEmailQueuePublisher(
    IAmazonSQS sqs,
    IOptions<SqsOptions> options)
    : IEmailQueuePublisher
{
    /// <summary>
    /// Publishes an email message to the configured SQS queue.
    /// </summary>
    public async Task<string> PublishAsync(
        EmailMessage message,
        CancellationToken cancellationToken)
    {
        var response = await sqs.SendMessageAsync(
            new SendMessageRequest
            {
                QueueUrl = options.Value.EmailQueueUrl,
                MessageBody = JsonSerializer.Serialize(
                    message,
                    JsonSerializerOptionsDefaults.Default)
            },
            cancellationToken);

        return response.MessageId;
    }
}
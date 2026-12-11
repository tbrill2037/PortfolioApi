using Amazon.SimpleEmailV2;
using Amazon.SimpleEmailV2.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Logging;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Infra.AWS.Configuration;
using Portfolio.Infra.Email.Configuration;

namespace Portfolio.Infra.AWS.Services.Email;

/// <summary>
/// Sends composed email messages through Amazon SES using raw MIME content.
/// </summary>
public sealed class SesEmailSender(
    IAmazonSimpleEmailServiceV2 ses,
    IOptions<SesOptions> sesOptions,
    IOptions<EmailOptions> emailOptions,
    ILogger<SesEmailSender> logger,
    IEmailResourceResolver resourceResolver)
    : IEmailSender
{
    /// <summary>
    /// Creates a MIME email message and sends it through Amazon SES.
    /// </summary>
    public async Task<string> SendAsync(
        EmailMessage message,
        string htmlBody,
        string textBody,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var mimeMessage = new MimeMessage();

        mimeMessage.From.Add(new MailboxAddress(
            emailOptions.Value.FromName,
            emailOptions.Value.FromEmail));
        mimeMessage.To.Add(
            MailboxAddress.Parse(message.RecipientEmail.Address));
        mimeMessage.Subject = message.Subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = htmlBody,
            TextBody = textBody
        };

        foreach (var resource in message.Resources)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var content = await resourceResolver.ResolveAsync(
                resource,
                cancellationToken);

            if (content.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Email resource '{resource.FileName}' resolved to an empty file.");
            }

            var contentTypeParts =
                resource.ContentType.Split(
                    '/',
                    2,
                    StringSplitOptions.RemoveEmptyEntries);

            if (contentTypeParts.Length != 2)
            {
                throw new InvalidOperationException(
                    $"Invalid email resource content type '{resource.ContentType}'.");
            }

            var mimePart = new MimePart(
                contentTypeParts[0],
                contentTypeParts[1])
            {
                Content = new MimeContent(new MemoryStream(content)),
                FileName = resource.FileName,
                ContentTransferEncoding = ContentEncoding.Base64
            };

            if (resource.IsInline)
            {
                AddInlineResource(
                    bodyBuilder,
                    mimePart,
                    resource);
            }
            else
            {
                AddAttachment(
                    bodyBuilder,
                    mimePart,
                    resource);
            }
        }

        mimeMessage.Body = bodyBuilder.ToMessageBody();

        using var memoryStream = new MemoryStream();

        await mimeMessage.WriteToAsync(
            memoryStream,
            cancellationToken);

        logger.LogInformation(
            "{EventName} | Email MIME created. SizeBytes={SizeBytes}, ResourceCount={ResourceCount}, InlineResourceCount={InlineResourceCount}",
            EmailLogEvents.Provider.EmailMimeCreated,
            memoryStream.Length,
            message.Resources.Count,
            message.Resources.Count(x => x.IsInline));


        // SES must receive the stream from the beginning.
        memoryStream.Position = 0;


        var request = new SendEmailRequest
        {
            FromEmailAddress = emailOptions.Value.FromEmail,
            ConfigurationSetName = sesOptions.Value.ConfigurationSet,
            Content = new Amazon.SimpleEmailV2.Model.EmailContent
            {
                Raw = new RawMessage
                {
                    Data = memoryStream
                }
            }
        };

        logger.LogInformation(
            "{EventName} | Sending raw MIME email through provider. Recipient={Recipient}, TemplateType={TemplateType}, MimeSizeBytes={MimeSizeBytes}",
            EmailLogEvents.Provider.ProviderSendStarted,
            message.RecipientEmail.Address,
            message.TemplateType,
            memoryStream.Length);

        try
        {
            var response = await ses.SendEmailAsync(
                request,
                cancellationToken);

            logger.LogInformation(
                "{EventName} | Email accepted. MessageId={MessageId}",
                EmailLogEvents.Provider.EmailAccepted,
                response.MessageId);

            return response.MessageId;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning(
                "{EventName} | Email send cancelled.",
                EmailLogEvents.Provider.SendCancelled);

            throw;
        }
        catch (AmazonSimpleEmailServiceV2Exception ex)
        {
            logger.LogError(
                ex,
                "{EventName} | Email rejected. ErrorCode={ErrorCode}",
                EmailLogEvents.Provider.SendFailed,
                ex.ErrorCode);

            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "{EventName} | Unexpected email sending failure.",
                EmailLogEvents.Provider.SendFailed);

            throw;
        }
    }

    private static void AddInlineResource(
        BodyBuilder bodyBuilder,
        MimePart mimePart,
        EmailResource resource)
    {
        if (string.IsNullOrWhiteSpace(resource.ContentId))
        {
            throw new InvalidOperationException(
                $"Inline email resource '{resource.FileName}' requires a ContentId.");
        }

        mimePart.ContentId = resource.ContentId;

        mimePart.ContentDisposition =
            new ContentDisposition(ContentDisposition.Inline)
            {
                FileName = resource.FileName
            };

        bodyBuilder.LinkedResources.Add(mimePart);
    }

    private static void AddAttachment(
        BodyBuilder bodyBuilder,
        MimePart mimePart,
        EmailResource resource)
    {
        mimePart.ContentDisposition =
            new ContentDisposition(ContentDisposition.Attachment)
            {
                FileName = resource.FileName
            };

        bodyBuilder.Attachments.Add(mimePart);
    }
}
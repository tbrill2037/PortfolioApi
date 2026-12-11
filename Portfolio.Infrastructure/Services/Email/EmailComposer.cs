using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Exceptions.Email;
using Portfolio.Application.Common.Interfaces.Email;
using Portfolio.Application.Common.Models.Email;
using Portfolio.Application.Common.Serialization;
using Portfolio.Infra.Email.Configuration;
using Portfolio.Infra.Email.Interfaces;
using Portfolio.Infra.Email.Models;
using System.Text.Json;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Composes email content by rendering templates, layouts, and branding components.
/// </summary>
public sealed class EmailComposer(
    IOptions<EmailBrandingOptions> brandingOptions,
    IEmailViewRenderer renderer,
    IEmailTemplateModelResolver templateResolver)
    : IEmailComposer
{
    /// <summary>
    /// Composes HTML and plain-text email content from a strongly typed template model.
    /// </summary>
    public async Task<EmailContent> ComposeAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (message.TemplateModel is null)
        {
            throw new InvalidTemplateModelException(message.TemplateType.ToString());
        }

        var modelType = templateResolver.Resolve(message.TemplateType, message.TemplatePath);

        if (!typeof(IEmailTemplateModel).IsAssignableFrom(modelType))
        {
            throw new InvalidTemplateModelException(message.TemplateType.ToString());
        }

        IEmailTemplateModel templateModel;

        if (message.TemplateModel is JsonElement json)
        {
            templateModel =
                JsonSerializer.Deserialize(json.GetRawText(), modelType, JsonSerializerOptionsDefaults.Default)
                as IEmailTemplateModel
                ?? throw new InvalidTemplateModelException(message.TemplateType.ToString());
        }
        else if (message.TemplateModel is IEmailTemplateModel existingModel)
        {
            templateModel = existingModel;
        }
        else
        {
            throw new InvalidTemplateModelException(message.TemplateType.ToString());
        }

        var context = new EmailTemplateContext
        {
            Message = message,
            TemplateModel = templateModel,
            Branding = brandingOptions.Value
        };

        try
        {
            var body = await renderer.RenderAsync(
                message.TemplatePath,
                context,
                cancellationToken);

            var header = await renderer.RenderPartialAsync(
                EmailTemplatePaths.GetHeader(message.TemplateType),
                context,
                cancellationToken);

            var footer = await renderer.RenderPartialAsync(
                EmailTemplatePaths.GetFooter(message.TemplateType),
                context,
                cancellationToken);

            var html = await renderer.RenderLayoutAsync(
                body,
                header,
                footer,
                cancellationToken);

            return new EmailContent(
                HtmlBody: html,
                TextBody: GeneratePlainText(html));
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidEmailTemplateException(message.TemplateType.ToString(), ex);
        }
    }

    /// <summary>
    /// Generates a basic plain-text representation from rendered HTML.
    /// </summary>
    private static string GeneratePlainText(string html)
    {
        return html
            .Replace("<br>", "\n")
            .Replace("<p>", "")
            .Replace("</p>", "\n");
    }
}
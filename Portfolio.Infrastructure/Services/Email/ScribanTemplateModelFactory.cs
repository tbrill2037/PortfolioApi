using System.Net;
using Portfolio.Application.Common.Models.Email;
using Scriban.Runtime;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Converts strongly typed email template models into Scriban script objects.
///
/// This class is the security boundary between application data
/// and HTML email templates. User-controlled values are HTML encoded
/// before being exposed to Scriban.
/// </summary>
public static class ScribanTemplateModelFactory
{
    /// <summary>
    /// Creates a safe Scriban object from an email template model.
    /// </summary>
    public static ScriptObject Create(IEmailTemplateModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        return model switch
        {
            ContactEmailModel contact => CreateContactEmailModel(contact),

            NewsletterEmailModel newsletter => CreateNewsletterEmailModel(newsletter),

            _ => throw new InvalidOperationException($"Unsupported email template model '{model.GetType().Name}'."),
        };
    }

    /// <summary>
    /// Creates the Scriban model for Contact Me emails.
    /// </summary>
    private static ScriptObject CreateContactEmailModel(ContactEmailModel model)
    {
        return new ScriptObject
        {
            ["Name"] = Encode(model.Name),
            ["Email"] = Encode(model.Email),
            ["Message"] = Encode(model.Message),
        };
    }

    private static ScriptObject CreateNewsletterEmailModel(NewsletterEmailModel model)
    {
        return new ScriptObject
        {
            ["Title"] = Encode(model.Title),
            ["Introduction"] = Encode(model.Introduction),
            ["Sections"] = model
                .Sections.Select(section => new ScriptObject
                {
                    ["Heading"] = Encode(section.Heading),
                    ["Content"] = Encode(section.Content),
                })
                .ToArray(),
            ["CallToActionText"] = model.CallToActionText is null ? null : Encode(model.CallToActionText),
            ["CallToActionUrl"] = EncodeNewsletterUrl(model.CallToActionUrl),
        };
    }

    /// <summary>
    /// HTML encodes user supplied values before rendering.
    /// </summary>
    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    private static string? EncodeNewsletterUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Newsletter call-to-action URLs must use HTTPS.");

        return Encode(url);
    }
}

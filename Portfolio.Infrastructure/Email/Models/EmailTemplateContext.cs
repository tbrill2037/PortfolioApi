using Portfolio.Application.Common.Models.Email;
using Portfolio.Infra.Email.Configuration;

namespace Portfolio.Infra.Email.Models;

/// <summary>
/// Represents the model passed to Scriban when rendering an email template.
/// </summary>
public sealed record EmailTemplateContext
{
    public required EmailMessage Message { get; init; }

    public required IEmailTemplateModel TemplateModel { get; init; }

    public required EmailBrandingOptions Branding { get; init; }
}

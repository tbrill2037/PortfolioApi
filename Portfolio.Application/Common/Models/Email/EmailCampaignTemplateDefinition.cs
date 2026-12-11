using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Models.Email;

/// <summary>
/// Defines the email type and template path used to render an email campaign.
/// </summary>
public sealed record EmailCampaignTemplateDefinition(
    EmailType EmailType,
    string TemplatePath);
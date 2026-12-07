using Portfolio.Domain.Enums.Email;

namespace Portfolio.Application.Common.Models.Email;

public sealed record EmailCampaignTemplateDefinition(
    EmailType EmailType,
    string TemplatePath);
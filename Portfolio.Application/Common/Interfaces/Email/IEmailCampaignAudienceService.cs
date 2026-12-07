
namespace Portfolio.Application.Common.Interfaces.Email;

public interface IEmailCampaignAudienceService
{
    Task<int> BuildAudienceAsync(
        Guid campaignId,
        CancellationToken cancellationToken);
}

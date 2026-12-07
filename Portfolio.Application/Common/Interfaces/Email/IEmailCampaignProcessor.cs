namespace Portfolio.Application.Common.Interfaces.Email;

public interface IEmailCampaignProcessor
{
    Task ProcessAsync(
        Guid campaignId,
        CancellationToken cancellationToken);
}
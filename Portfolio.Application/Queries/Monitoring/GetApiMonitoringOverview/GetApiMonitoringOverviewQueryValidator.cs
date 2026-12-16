using FluentValidation;

namespace Portfolio.Application.Queries.Monitoring.GetApiMonitoringOverview;

/// <summary>
/// Validates that the request time range uses UTC timestamps and that the end date is later than the start date.
/// </summary>
public sealed class GetApiMonitoringOverviewQueryValidator : AbstractValidator<GetApiMonitoringOverviewQuery>
{
    public GetApiMonitoringOverviewQueryValidator()
    {
        RuleFor(x => x.StartUtc)
            .Must(x => x.Kind == DateTimeKind.Utc)
            .WithMessage("The start date must be UTC.");

        RuleFor(x => x.EndUtc)
            .Must(x => x.Kind == DateTimeKind.Utc)
            .WithMessage("The end date must be UTC.");

        RuleFor(x => x.EndUtc)
            .GreaterThan(x => x.StartUtc)
            .WithMessage("The end date must be later than the start date.");
    }
}

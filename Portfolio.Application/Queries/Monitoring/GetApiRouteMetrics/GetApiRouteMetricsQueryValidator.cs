using FluentValidation;

namespace Portfolio.Application.Queries.Monitoring.GetApiRouteMetrics;

/// <summary>
/// Validates that the request time range uses UTC timestamps and that the end date is later than the start date.
/// </summary>
public sealed class GetApiRouteMetricsQueryValidator : AbstractValidator<GetApiRouteMetricsQuery>
{
    public GetApiRouteMetricsQueryValidator()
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

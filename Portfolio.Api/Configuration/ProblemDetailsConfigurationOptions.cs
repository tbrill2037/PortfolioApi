namespace Portfolio.Api.Configuration;

public sealed class ProblemDetailsConfigurationOptions
{
    public const string SectionName = "ProblemDetails";

    public required string BaseUrl { get; set; }
}

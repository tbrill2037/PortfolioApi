namespace Portfolio.Infra.Configuration.Security;

public sealed class CloudflareOptions
{
    public const string SectionName = "Cloudflare";

    public required TurnstileOptions Turnstile { get; init; }
}

public sealed class TurnstileOptions
{
    public const string SectionName = "Turnstile";

    public required string SecretKey { get; init; }

    public required string VerificationSite { get; init; }

    public required string[] AllowedHostnames { get; init; }
}

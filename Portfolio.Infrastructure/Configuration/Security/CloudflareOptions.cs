namespace Portfolio.Infra.Configuration.Security;

public sealed class CloudflareOptions
{
    public const string SectionName = "Cloudflare";

    public required TurnstileOptions Turnstile { get; set; }
}

public sealed class TurnstileOptions
{
    public const string SectionName = "Turnstile";
    public required string SecretKey { get; set; }
    public required string VerificationSite { get; set; }
    public required string[] AllowedHostnames { get; set; }
}
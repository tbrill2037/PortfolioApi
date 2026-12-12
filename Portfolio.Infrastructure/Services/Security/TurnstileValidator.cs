using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Interfaces.Security;
using Portfolio.Infra.Configuration.Security;

namespace Portfolio.Infra.Services.Security;

public sealed class TurnstileValidator(
    HttpClient httpClient,
    IOptions<TurnstileOptions> options)
    : ITurnstileValidator
{
    public async Task<bool> ValidateAsync(
        string token,
        string expectedAction,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        var response = await httpClient.PostAsJsonAsync(
            options.Value.VerificationSite,
            new
            {
                secret = options.Value.SecretKey,
                response = token
            },
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<TurnstileResponse>(
                cancellationToken: cancellationToken);

        return result is { Success: true }
            && result.Action == expectedAction
            && options.Value.AllowedHostnames.Contains(result.Hostname, StringComparer.OrdinalIgnoreCase);
    }

    private sealed record TurnstileResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; init; }

        [JsonPropertyName("hostname")]
        public string? Hostname { get; init; }

        [JsonPropertyName("action")]
        public string? Action { get; init; }
    }
}

namespace Portfolio.Infra.Services.Security;

using Microsoft.Extensions.Options;
using Portfolio.Application.Common.Interfaces.Security;
using Portfolio.Infra.Configuration.Security;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

public sealed class TurnstileValidator : ITurnstileValidator
{
    private readonly HttpClient _httpClient;
    private readonly TurnstileOptions _options;

    public TurnstileValidator(
        HttpClient httpClient,
        IOptions<TurnstileOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<bool> ValidateAsync(
        string token,
        string expectedAction,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        var response = await _httpClient.PostAsJsonAsync(
            _options.VerificationSite,
            new
            {
                secret = _options.SecretKey,
                response = token
            },
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<TurnstileResponse>(
                cancellationToken: cancellationToken);

        return result is { Success: true }
            && result.Action == expectedAction
            && _options.AllowedHostnames.Contains(result.Hostname, StringComparer.OrdinalIgnoreCase);
    }

    private sealed class TurnstileResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; init; }

        [JsonPropertyName("hostname")]
        public string? Hostname { get; init; }

        [JsonPropertyName("action")]
        public string? Action { get; init; }
    }
}
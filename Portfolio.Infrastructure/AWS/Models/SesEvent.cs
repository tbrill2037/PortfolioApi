using System.Text.Json.Serialization;

namespace Portfolio.Infra.AWS.Models;

/// <summary>
/// Represents an Amazon SES event notification received through Amazon SNS.
/// </summary>
public sealed class SesEvent
{
    [JsonPropertyName("EventType")]
    public string EventType { get; set; } = string.Empty;

    [JsonPropertyName("Bounce")]
    public SesBounce? Bounce { get; set; }

    [JsonPropertyName("Mail")]
    public SesMail Mail { get; set; } = new();
}

/// <summary>
/// Represents the mail metadata contained within an Amazon SES event.
/// </summary>
public sealed class SesMail
{
    [JsonPropertyName("MessageId")]
    public string MessageId { get; set; } = string.Empty;
}

/// <summary>
/// Represents the bounce information contained within an Amazon SES event.
/// </summary>
public sealed class SesBounce
{
    [JsonPropertyName("BounceType")]
    public string BounceType { get; set; } = string.Empty;
}

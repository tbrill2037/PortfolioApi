using Portfolio.Application.Common.Models.Email;

namespace Portfolio.Application.Common.Interfaces.Email;

/// <summary>
/// Parses provider event payloads into email events.
/// </summary>
public interface IEmailEventParser
{
    EmailEvent Parse(string payload);
}

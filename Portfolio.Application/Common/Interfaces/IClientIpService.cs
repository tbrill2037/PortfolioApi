namespace Portfolio.Application.Common.Interfaces;

/// <summary>
/// Provides access to the client's IP address for the current request.
/// </summary>
public interface IClientIpService
{
    string? GetClientIp();
}

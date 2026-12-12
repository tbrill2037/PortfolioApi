using Microsoft.AspNetCore.Http;
using Portfolio.Application.Common.Interfaces;

namespace Portfolio.Infra.Services;

/// <summary>
/// Provides access to the current request client IP address.
/// </summary>
public sealed class ClientIpService(IHttpContextAccessor httpContextAccessor) : IClientIpService
{
    public string? GetClientIp()
    {
        return httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    }
}

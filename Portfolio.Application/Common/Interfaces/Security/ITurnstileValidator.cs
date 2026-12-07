namespace Portfolio.Application.Common.Interfaces.Security;

public interface ITurnstileValidator
{
    Task<bool> ValidateAsync(
        string token,
        string expectedAction,
        CancellationToken cancellationToken = default);
}
using Portfolio.Application.Common.Interfaces.Email;
using System.Collections.Concurrent;

namespace Portfolio.Infra.Services.Email;

/// <summary>
/// Caches loaded email templates to avoid repeatedly reading embedded template resources.
/// </summary>
public sealed class CachedEmailTemplateLoader(IEmailTemplateLoader templateLoader) : IEmailTemplateLoader
{
    private readonly ConcurrentDictionary<string, Lazy<Task<string>>> _cache = new();

    /// <summary>
    /// Loads an email template from cache or the underlying template loader.
    /// </summary>
    public Task<string> LoadAsync(string templatePath, CancellationToken cancellationToken)
    {
        var cachedTemplate = _cache.GetOrAdd(
            templatePath,
            path => new Lazy<Task<string>>(
                () => templateLoader.LoadAsync(path, CancellationToken.None),
                LazyThreadSafetyMode.ExecutionAndPublication));

        return cachedTemplate.Value.WaitAsync(cancellationToken);
    }
}
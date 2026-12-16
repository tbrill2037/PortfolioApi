using Portfolio.Api.Middleware;

namespace Portfolio.Api.Extensions;

/// <summary>
/// Configures the application's HTTP middleware pipeline.
/// </summary>
public static class ApplicationBuilderExtensions
{
    public static WebApplication UseApiMiddleware(this WebApplication app)
    {
        app.UseStatusCodePages();

        app.UseForwardedHeaders();
        app.UseHttpsRedirection();

        app.UseRouting();

        app.UseMiddleware<ApiRequestMetricsMiddleware>();
        app.UseMiddleware<ApiExceptionMiddleware>();

        app.UseCors("CorsPolicy");
        app.UseRateLimiter();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseApiDocumentationRobots();

        return app;
    }
}

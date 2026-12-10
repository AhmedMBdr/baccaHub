using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Web.Infrastructure;

/// <summary>
/// Cross-cutting HTTP security settings. Wired up in Program.cs:
/// antiforgery filter, HSTS, and the "auth" rate-limit policy.
/// </summary>
public static class SecurityConfiguration
{
    // Name used by [EnableRateLimiting(SecurityConfiguration.AuthRateLimitPolicy)].
    public const string AuthRateLimitPolicy = "auth";

    /// <summary>
    /// Global CSRF protection. Every unsafe request (POST/PUT/PATCH/DELETE) must carry a
    /// valid antiforgery token, otherwise it is rejected with 400 before the action runs.
    /// Razor forms add the token automatically; AJAX must send the configured header.
    /// </summary>
    public static void ConfigureMvcSecurity(MvcOptions options)
    {
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    }

    /// <summary>
    /// HSTS tells browsers to use HTTPS only for a year (production only, see Program.cs).
    /// </summary>
    public static void ConfigureHsts(HstsOptions options)
    {
        options.MaxAge = TimeSpan.FromDays(365);
        options.IncludeSubDomains = true;
        options.Preload = false;
    }

    /// <summary>
    /// "auth" policy: 10 requests per minute per client IP, fixed window, no queue.
    /// Applied to Register/Login/InstructorRegistration. Note: behind a proxy all clients
    /// may share the proxy IP unless forwarded headers are configured.
    /// </summary>
    public static void ConfigureRateLimiter(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(AuthRateLimitPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                // The partition key: one bucket per remote IP ("unknown" if unavailable).
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
    }
}

using Microsoft.AspNetCore.Http;

namespace ERP.BuildingBlocks.Api.Middleware;

/// <summary>
/// Sets the response security headers required by security-standard.md's "Security Headers" section
/// (HSTS, X-Content-Type-Options, X-Frame-Options, Referrer-Policy, Content-Security-Policy,
/// Permissions-Policy) on every response, including error responses, so it must run early in the
/// pipeline - right after ExceptionHandlingMiddleware.
/// </summary>
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    // Intentionally relaxed ('unsafe-inline') so Swagger UI (Development-only, app.UseSwaggerUI()) keeps
    // working out of the box. Tighten this further if/when a dedicated admin UI needs a stricter policy.
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:";

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;

            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
            headers["Content-Security-Policy"] = ContentSecurityPolicy;

            // Never send HSTS over plain HTTP - it would instruct browsers to force HTTPS even for
            // local HTTP dev/testing, which is not a security guarantee we can back on plain HTTP anyway.
            if (context.Request.IsHttps)
            {
                headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
            }

            return Task.CompletedTask;
        });

        await next(context);
    }
}

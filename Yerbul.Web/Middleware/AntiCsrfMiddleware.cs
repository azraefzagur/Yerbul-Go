using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Yerbul.Web.Middleware;

public class AntiCsrfMiddleware {
    private readonly RequestDelegate _next;
    private readonly ILogger<AntiCsrfMiddleware> _logger;

    public AntiCsrfMiddleware(RequestDelegate next, ILogger<AntiCsrfMiddleware> logger) {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context) {
        var method = context.Request.Method;

        // 1. Safe HTTP methods don't modify state (GET, HEAD, OPTIONS, TRACE)
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method)) {
            await _next(context);
            return;
        }

        var path = context.Request.Path.Value ?? "";

        // 2. Public auth endpoints where user has no session yet
        if (path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase) || 
            path.Equals("/api/auth/register", StringComparison.OrdinalIgnoreCase)) {
            await _next(context);
            return;
        }

        // 3. If authenticated via standard Bearer token header, CSRF is not possible
        if (context.Request.Headers.TryGetValue("Authorization", out var authHeader) &&
            authHeader.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) {
            await _next(context);
            return;
        }

        // 4. For state-changing requests using cookie authentication:
        // Validate Origin / Referer against Host and require custom header
        var host = context.Request.Host.Value;
        bool isOriginValid = false;

        // Check Origin header
        if (context.Request.Headers.TryGetValue("Origin", out var originHeader) && !string.IsNullOrWhiteSpace(originHeader)) {
            if (Uri.TryCreate(originHeader.ToString(), UriKind.Absolute, out var originUri)) {
                if (string.Equals(originUri.Authority, host, StringComparison.OrdinalIgnoreCase)) {
                    isOriginValid = true;
                }
            }
        }
        // Fallback to Referer header if Origin is not present
        else if (context.Request.Headers.TryGetValue("Referer", out var refererHeader) && !string.IsNullOrWhiteSpace(refererHeader)) {
            if (Uri.TryCreate(refererHeader.ToString(), UriKind.Absolute, out var refererUri)) {
                if (string.Equals(refererUri.Authority, host, StringComparison.OrdinalIgnoreCase)) {
                    isOriginValid = true;
                }
            }
        }

        // Validate custom header
        bool hasCustomHeader = false;
        if (context.Request.Headers.TryGetValue("X-Requested-With", out var xReq) &&
            string.Equals(xReq.ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)) {
            hasCustomHeader = true;
        }

        // If Origin header was explicitly present, it MUST match host
        if (context.Request.Headers.TryGetValue("Origin", out var explicitOrigin) && !string.IsNullOrWhiteSpace(explicitOrigin)) {
            if (Uri.TryCreate(explicitOrigin.ToString(), UriKind.Absolute, out var expUri) &&
                !string.Equals(expUri.Authority, host, StringComparison.OrdinalIgnoreCase)) {
                _logger.LogWarning("CSRF blocked cross-origin request: Origin={Origin}, Host={Host}", explicitOrigin, host);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"message\":\"CSRF doğrulaması başarısız oldu.\"}");
                return;
            }
        }

        // If Referer header was explicitly present, it MUST match host
        if (context.Request.Headers.TryGetValue("Referer", out var explicitReferer) && !string.IsNullOrWhiteSpace(explicitReferer)) {
            if (Uri.TryCreate(explicitReferer.ToString(), UriKind.Absolute, out var refUri) &&
                !string.Equals(refUri.Authority, host, StringComparison.OrdinalIgnoreCase)) {
                _logger.LogWarning("CSRF blocked cross-origin request: Referer={Referer}, Host={Host}", explicitReferer, host);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"message\":\"CSRF doğrulaması başarısız oldu.\"}");
                return;
            }
        }

        if (isOriginValid || hasCustomHeader) {
            await _next(context);
            return;
        }

        _logger.LogWarning("CSRF blocked request to {Path}: Missing valid Origin/Referer or custom header.", path);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync("{\"message\":\"CSRF doğrulaması başarısız oldu.\"}");
    }
}

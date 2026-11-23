using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Yerbul.Web.Middleware;

public class GlobalExceptionMiddleware {
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger) {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context) {
        try {
            await _next(context);
        }
        catch (Exception ex) {
            _logger.LogError(ex, "Sistemde beklenmeyen bir hata oluştu.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            await HandleExceptionAsync(context);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context) {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var response = new {
            StatusCode = context.Response.StatusCode,
            Message = "İşleminiz sırasında bir hata oluştu. Lütfen daha sonra tekrar deneyin."
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}

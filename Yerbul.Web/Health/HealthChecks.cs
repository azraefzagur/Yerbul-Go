using System.Net.Sockets;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Yerbul.Domain.Email;
using Yerbul.Infrastructure.Data;

namespace Yerbul.Web.Health;

/// <summary>
/// Health endpoints for containers and load balancers.
///   /health/live  — the process answers; no dependency is touched.
///   /health/ready — SQL Server (required), Ollama and SMTP (degraded only).
/// Responses carry statuses and timings only, never exception text or hosts.
/// </summary>
public static class HealthEndpoints {
    public const string ReadyTag = "ready";

    public static IServiceCollection AddYerbulHealthChecks(this IServiceCollection services, IConfiguration configuration) {
        var checks = services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", HealthStatus.Unhealthy, new[] { ReadyTag }, TimeSpan.FromSeconds(5))
            .AddCheck<SmtpHealthCheck>("smtp", HealthStatus.Degraded, new[] { ReadyTag }, TimeSpan.FromSeconds(5));
        if (string.Equals(configuration["AI:Provider"], "Ollama", StringComparison.OrdinalIgnoreCase)) {
            services.AddHttpClient(OllamaHealthCheck.ClientName, client => {
                client.BaseAddress = new Uri((configuration["Ollama:Endpoint"] ?? "http://localhost:11434").TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(5);
            });
            checks.AddCheck<OllamaHealthCheck>("ollama", HealthStatus.Degraded, new[] { ReadyTag }, TimeSpan.FromSeconds(5));
        }
        return services;
    }

    public static void MapYerbulHealthChecks(this WebApplication app) {
        app.MapHealthChecks("/health/live", new() { Predicate = _ => false, ResponseWriter = WriteAsync });
        app.MapHealthChecks("/health/ready", new() {
            Predicate = check => check.Tags.Contains(ReadyTag),
            ResponseWriter = WriteAsync,
            // Degraded (AI or SMTP down) still serves traffic; only Unhealthy is 503.
            ResultStatusCodes = {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status200OK,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
            }
        });
    }

    private static Task WriteAsync(HttpContext context, HealthReport report) {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        var payload = new {
            status = report.Status.ToString(),
            durationMs = (int)report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.ToDictionary(e => e.Key, e => new {
                status = e.Value.Status.ToString(),
                durationMs = (int)e.Value.Duration.TotalMilliseconds,
                description = e.Value.Description
            })
        };
        return context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

public sealed class DatabaseHealthCheck : IHealthCheck {
    private readonly IDbConnectionFactory _db;
    public DatabaseHealthCheck(IDbConnectionFactory db) => _db = db;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) {
        try {
            using var conn = _db.CreateConnection();
            await conn.ExecuteScalarAsync<int>(new CommandDefinition("SELECT 1", cancellationToken: cancellationToken));
            return HealthCheckResult.Healthy();
        } catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested) {
            return new HealthCheckResult(context.Registration.FailureStatus, "Database is not reachable.", ex);
        }
    }
}

public sealed class OllamaHealthCheck : IHealthCheck {
    public const string ClientName = "health-ollama";
    private readonly IHttpClientFactory _clients;
    public OllamaHealthCheck(IHttpClientFactory clients) => _clients = clients;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) {
        try {
            using var response = await _clients.CreateClient(ClientName).GetAsync("api/tags", cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy()
                : new HealthCheckResult(context.Registration.FailureStatus, "Ollama answered with an error status.");
        } catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested) {
            return new HealthCheckResult(context.Registration.FailureStatus, "Ollama is not reachable; Yeri answers are unavailable.", ex);
        }
    }
}

/// <summary>Opens a TCP connection to the SMTP server; does not log in or send.</summary>
public sealed class SmtpHealthCheck : IHealthCheck {
    private readonly IOptionsMonitor<EmailOptions> _options;
    public SmtpHealthCheck(IOptionsMonitor<EmailOptions> options) => _options = options;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) {
        var options = _options.CurrentValue;
        if (!options.IsDeliveryEnabled) return HealthCheckResult.Healthy("Email delivery is disabled.");
        try {
            using var client = new TcpClient();
            await client.ConnectAsync(options.Host, options.Port, cancellationToken);
            return HealthCheckResult.Healthy();
        } catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested) {
            return new HealthCheckResult(context.Registration.FailureStatus, "SMTP server is not reachable; emails wait in the outbox.", ex);
        }
    }
}

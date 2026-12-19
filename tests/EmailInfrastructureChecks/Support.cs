using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Yerbul.Domain.Email;

namespace EmailInfrastructureChecks;

sealed class StaticOptions(EmailOptions value) : IOptionsMonitor<EmailOptions> {
    public EmailOptions CurrentValue => value;
    public EmailOptions Get(string? name) => value;
    public IDisposable? OnChange(Action<EmailOptions, string?> listener) => null;
}

/// <summary>Collects every log line so tests can assert that secrets never appear.</summary>
sealed class CapturingLoggerProvider : ILoggerProvider {
    public ConcurrentQueue<string> Lines { get; } = new();
    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);
    public void Dispose() { }
    public string All => string.Join("\n", Lines);

    private sealed class Logger(CapturingLoggerProvider owner, string category) : ILogger {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            owner.Lines.Enqueue($"{logLevel} {category}: {formatter(state, exception)} {exception}");
    }
}

/// <summary>In-memory repository for offline enqueue tests.</summary>
sealed class RecordingOutboxRepository : IEmailOutboxRepository {
    public List<EmailOutboxMessage> Inserted { get; } = new();
    public Task<(bool Inserted, Guid Id)> InsertAsync(EmailOutboxMessage message, CancellationToken ct) {
        Inserted.Add(message);
        return Task.FromResult((true, message.Id));
    }
    public Task<EmailOutboxMessage?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(Inserted.FirstOrDefault(m => m.Id == id));
    public Task<int> CancelExpiredAsync(DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    public Task<int> FailExhaustedLeasesAsync(DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    public Task<IReadOnlyList<EmailOutboxMessage>> ClaimBatchAsync(int b, Guid l, DateTime n, DateTime u, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> MarkSentAsync(Guid id, Guid lockId, DateTime nowUtc, string? p, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> MarkRetryAsync(Guid id, Guid lockId, DateTime next, string error, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> MarkFailedAsync(Guid id, Guid lockId, DateTime nowUtc, string error, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> MarkCancelledAsync(Guid id, Guid lockId, DateTime nowUtc, string reason, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> ReleaseAsync(Guid id, Guid lockId, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    public Task<int> DeleteCompletedBeforeAsync(DateTime cutoffUtc, int batchSize, CancellationToken ct) => throw new NotSupportedException();
}

/// <summary>A TCP server that accepts connections and never answers (SMTP timeout simulation).</summary>
sealed class SilentSmtpServer : IDisposable {
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly List<TcpClient> _clients = new();
    private readonly CancellationTokenSource _stop = new();
    public int Port { get; }
    public SilentSmtpServer() {
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _ = Task.Run(async () => {
            while (!_stop.IsCancellationRequested) {
                try { var c = await _listener.AcceptTcpClientAsync(_stop.Token); lock (_clients) _clients.Add(c); }
                catch { break; }
            }
        });
    }
    public void Dispose() {
        _stop.Cancel();
        _listener.Stop();
        lock (_clients) foreach (var c in _clients) c.Dispose();
    }
}

static class Net {
    /// <summary>A loopback port with nothing listening on it.</summary>
    public static int ClosedPort() {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    public static bool CanConnect(string host, int port) {
        try {
            using var client = new TcpClient();
            return client.ConnectAsync(host, port).Wait(TimeSpan.FromSeconds(2)) && client.Connected;
        } catch { return false; }
    }
}

/// <summary>Minimal client for the local Mailpit REST API.</summary>
sealed class MailpitClient(string baseUrl) {
    private readonly HttpClient _http = new() { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(10) };

    public async Task<bool> IsAvailableAsync() {
        try { return (await _http.GetAsync("api/v1/info")).IsSuccessStatusCode; } catch { return false; }
    }

    public async Task<List<JsonElement>> WaitForMessagesToAsync(string recipient, int expected, TimeSpan timeout) {
        var until = DateTime.UtcNow + timeout;
        while (true) {
            var result = await _http.GetFromJsonAsync<JsonElement>($"api/v1/search?query={Uri.EscapeDataString("to:\"" + recipient + "\"")}");
            var list = result.GetProperty("messages").EnumerateArray().ToList();
            if (list.Count >= expected || DateTime.UtcNow > until) return list;
            await Task.Delay(250);
        }
    }

    public Task<JsonElement> GetMessageAsync(string id) => _http.GetFromJsonAsync<JsonElement>($"api/v1/message/{id}");
    public Task<JsonElement> GetHeadersAsync(string id) => _http.GetFromJsonAsync<JsonElement>($"api/v1/message/{id}/headers");
}

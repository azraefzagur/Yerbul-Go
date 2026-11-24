using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;

namespace Yerbul.Web.Services;

public sealed class YeriModelStatus
{
    private string _state = "warming";
    private string? _errorCode;

    public string State => Volatile.Read(ref _state);
    public string? ErrorCode => Volatile.Read(ref _errorCode);

    public void Set(string state, string? errorCode = null)
    {
        Volatile.Write(ref _errorCode, errorCode);
        Volatile.Write(ref _state, state);
    }
}

public sealed class YeriModelWarmupService(
    IHttpClientFactory clients,
    IConfiguration configuration,
    YeriModelStatus status,
    ILogger<YeriModelWarmupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var model = configuration["Ollama:Model"] ?? "qwen3:4b";
        var keepAliveSetting = configuration["Ollama:KeepAlive"] ?? "-1";
        object keepAlive = long.TryParse(keepAliveSetting, out var seconds) ? seconds : keepAliveSetting;

        while (!stoppingToken.IsCancellationRequested)
        {
            var elapsed = Stopwatch.StartNew();
            try
            {
                using var response = await clients.CreateClient("YeriOllamaWarmup")
                    .PostAsJsonAsync("api/generate", new
                    {
                        model,
                        prompt = "",
                        stream = false,
                        keep_alive = keepAlive
                    }, stoppingToken);
                if (!response.IsSuccessStatusCode)
                {
                    var reason = response.StatusCode == HttpStatusCode.NotFound ? "ModelMissing" : "Unavailable";
                    status.Set("unavailable", reason);
                    logger.LogWarning("Yeri model warmup failed after {ElapsedMs} ms: HTTP {StatusCode}",
                        elapsed.ElapsedMilliseconds, (int)response.StatusCode);
                }
                else
                {
                    status.Set("ready");
                    logger.LogInformation("Yeri model {Model} ready after {ElapsedMs} ms", model, elapsed.ElapsedMilliseconds);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                status.Set("unavailable", ex is TaskCanceledException ? "Timeout" : "Unavailable");
                logger.LogWarning(ex, "Yeri model warmup failed after {ElapsedMs} ms", elapsed.ElapsedMilliseconds);
            }

            // A successful no-op request also restores the model after an Ollama restart.
            await Task.Delay(status.State == "ready" ? TimeSpan.FromMinutes(5) : TimeSpan.FromSeconds(15), stoppingToken);
        }
    }
}

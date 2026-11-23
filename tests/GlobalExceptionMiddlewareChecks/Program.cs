using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Yerbul.Web.Middleware;

const string internalDetails = "SQL Server password=private; stack=/internal/path";
var logger = new CaptureLogger();
var failure = new InvalidOperationException(internalDetails);
var middleware = new GlobalExceptionMiddleware(_ => throw failure, logger);
var context = new DefaultHttpContext();
context.Response.Body = new MemoryStream();
context.Response.Headers["X-Internal-Debug"] = internalDetails;

await middleware.InvokeAsync(context);

context.Response.Body.Position = 0;
var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
using var json = JsonDocument.Parse(body);
Check(context.Response.StatusCode == StatusCodes.Status500InternalServerError, "Expected HTTP 500.");
Check(context.Response.ContentType == "application/json", "Expected JSON content type.");
Check(json.RootElement.GetProperty("StatusCode").GetInt32() == 500, "Expected status code in JSON.");
Check(!string.IsNullOrWhiteSpace(json.RootElement.GetProperty("Message").GetString()), "Expected general message.");
Check(!json.RootElement.TryGetProperty("DetailedMessage", out _), "DetailedMessage must not be sent.");
Check(!body.Contains(internalDetails, StringComparison.Ordinal), "Internal details leaked in response.");
Check(!context.Response.Headers.ContainsKey("X-Internal-Debug"), "Old response headers were retained.");
Check(ReferenceEquals(logger.LoggedException, failure), "Exception was not logged on the server.");

var success = new DefaultHttpContext();
success.Response.Body = new MemoryStream();
var successMiddleware = new GlobalExceptionMiddleware(async ctx => await ctx.Response.WriteAsync("ok"), logger);
await successMiddleware.InvokeAsync(success);
success.Response.Body.Position = 0;
Check(success.Response.StatusCode == 200, "Successful response status changed.");
Check(await new StreamReader(success.Response.Body).ReadToEndAsync() == "ok", "Successful response body changed.");

Console.WriteLine("GlobalExceptionMiddleware checks passed.");

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

sealed class CaptureLogger : ILogger<GlobalExceptionMiddleware>
{
    public Exception? LoggedException { get; private set; }

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => EmptyScope.Instance;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (logLevel == LogLevel.Error) LoggedException = exception;
    }

    private sealed class EmptyScope : IDisposable
    {
        public static readonly EmptyScope Instance = new();
        public void Dispose() { }
    }
}

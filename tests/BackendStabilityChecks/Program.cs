using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Yerbul.Web.Security;

// Phase 0.3 + Phase 1 regression suite. These are isolated-process tests that
// boot the real Yerbul.Web pipeline against an in-memory TestServer so that
// middleware ordering, rate-limit policies, API 404 routing, and the email-
// change block are exercised exactly as deployed.
//
// The active-account validator is replaced only in this in-memory test host;
// production JWT validation still checks the SQL-backed account state.
int failures = 0;
void Check(string name, bool condition, string? detail = null)
{
    if (condition) Console.WriteLine("PASS " + name);
    else { failures++; Console.WriteLine("FAIL " + name + (detail is null ? "" : (" -- " + detail))); }
}

const string TestSecret = "test-secret-at-least-32-bytes-for-jwt-validation-hs256-ok";
const string TestIssuer = "YerBulGo";
const string TestAudience = "YerBulGoUsers";

// Yerbul.Web/Program.cs reads JwtSettings:Secret inline (before
// WebApplicationFactory.WithWebHostBuilder config is merged). Environment
// variables are read by WebApplication.CreateBuilder itself, so they land in
// time. We set them scoped to this process only.
Environment.SetEnvironmentVariable("JwtSettings__Secret",   TestSecret);
Environment.SetEnvironmentVariable("JwtSettings__Issuer",   TestIssuer);
Environment.SetEnvironmentVariable("JwtSettings__Audience", TestAudience);
Environment.SetEnvironmentVariable("AuthRateLimiting__LoginPerMinutePerIp",            "3");
Environment.SetEnvironmentVariable("AuthRateLimiting__RegisterPerMinutePerIp",         "2");
Environment.SetEnvironmentVariable("AuthRateLimiting__PasswordChangePerMinutePerUser", "2");
Environment.SetEnvironmentVariable("AuthRateLimiting__QueueLimit",                     "0");

string IssueToken(string userId, string role)
{
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecret));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        issuer: TestIssuer, audience: TestAudience,
        claims: new[] {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        },
        expires: DateTime.UtcNow.AddMinutes(15),
        signingCredentials: creds);
    return new JwtSecurityTokenHandler().WriteToken(token);
}

// Use any public type from the Yerbul.Web assembly as the entry-point marker.
// Yerbul.Web.Middleware.AntiCsrfMiddleware is a stable, long-lived public class.
// The content root must point at the real Yerbul.Web project folder so that
// wwwroot/ and MVC views are discoverable. The repo has no .sln file, so we
// resolve the path explicitly from this test's build output.
var contentRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
    "..", "..", "..", "..", "..", "Yerbul.Web"));
var factory = new WebApplicationFactory<Yerbul.Web.Middleware.AntiCsrfMiddleware>()
    .WithWebHostBuilder(builder =>
    {
        builder.ConfigureTestServices(services =>
            services.AddSingleton<IAccountActiveValidator, TestAccountActiveValidator>());
        builder.UseContentRoot(contentRoot);
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration(cfg =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Secret"]           = TestSecret,
                ["JwtSettings:Issuer"]           = TestIssuer,
                ["JwtSettings:Audience"]         = TestAudience,
                ["JwtSettings:ExpiryMinutes"]    = "60",
                // Tighten rate limits so tests do not have to send thousands of
                // requests to trip them.
                ["AuthRateLimiting:LoginPerMinutePerIp"]            = "3",
                ["AuthRateLimiting:RegisterPerMinutePerIp"]         = "2",
                ["AuthRateLimiting:PasswordChangePerMinutePerUser"] = "2",
                ["AuthRateLimiting:QueueLimit"]                     = "0",
                // The AI pipeline should stay in Ollama mode; these tests never
                // reach it but the startup validator requires a consistent pair.
                ["AI:Provider"]                  = "Ollama",
                ["Ollama:Endpoint"]              = "http://localhost:11434",
                // Do NOT touch the real database. ConnectionString is only
                // consulted when a controller actually opens a connection.
                ["ConnectionStrings:DefaultConnection"] = "Server=.;Database=NoRealDb;Trusted_Connection=True;",
                // Independent of a developer's local appsettings.Development.json:
                // these checks expect email delivery to be off.
                ["Email:Enabled"]                = "false"
            });
        });
    });

using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

// -----------------------------------------------------------------------------
// 1. Unknown /api/* returns 404 JSON (F-CONFIG-01).
// -----------------------------------------------------------------------------
{
    var res = await client.GetAsync("/api/does-not-exist-xyz-" + Guid.NewGuid());
    Check("Unknown API path returns 404", res.StatusCode == HttpStatusCode.NotFound,
        "status=" + (int)res.StatusCode);
    var body = await res.Content.ReadAsStringAsync();
    Check("Unknown API path returns JSON body with API_ENDPOINT_NOT_FOUND",
        body.Contains("API_ENDPOINT_NOT_FOUND", StringComparison.Ordinal),
        "body=" + body);
    Check("Unknown API path has application/json content type",
        res.Content.Headers.ContentType?.MediaType == "application/json",
        "content-type=" + res.Content.Headers.ContentType?.MediaType);
}

// -----------------------------------------------------------------------------
// 2. SPA fallback still serves index.html for non-API paths.
// -----------------------------------------------------------------------------
{
    var res = await client.GetAsync("/some-frontend-route");
    Check("SPA fallback serves index.html for non-API path",
        res.StatusCode == HttpStatusCode.OK, "status=" + (int)res.StatusCode);
    Check("SPA fallback body contains #app root",
        (await res.Content.ReadAsStringAsync()).Contains("<div id=\"app\">", StringComparison.Ordinal));
}

// -----------------------------------------------------------------------------
// 3. Email change needs email delivery (roadmap §3.2). These checks run with
//    email disabled, so the endpoint answers 503 EMAIL_UNAVAILABLE before it
//    touches the database.
// -----------------------------------------------------------------------------
{
    var req = new HttpRequestMessage(HttpMethod.Put, "/api/auth/me/email")
    {
        Content = JsonContent.Create(new { newEmail = "new@example.com", currentPassword = "irrelevant" })
    };
    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", IssueToken("99999", "user"));
    req.Headers.Add("X-Requested-With", "XMLHttpRequest"); // CSRF
    var res = await client.SendAsync(req);
    Check("PUT /api/auth/me/email returns 503 while email is disabled",
        res.StatusCode == HttpStatusCode.ServiceUnavailable, "status=" + (int)res.StatusCode);
    var body = await res.Content.ReadAsStringAsync();
    Check("Email change response carries EMAIL_UNAVAILABLE code",
        body.Contains("EMAIL_UNAVAILABLE", StringComparison.Ordinal),
        "body=" + body);
    Check("Email change response has a localized message",
        body.Contains("E-posta gönderimi", StringComparison.Ordinal),
        "body=" + body);
}

// -----------------------------------------------------------------------------
// 4. Unauthenticated email change request is 401, so the endpoint's answers
//    cannot be used as an oracle to probe accounts.
// -----------------------------------------------------------------------------
{
    var req = new HttpRequestMessage(HttpMethod.Put, "/api/auth/me/email")
    {
        Content = JsonContent.Create(new { newEmail = "x@example.com" })
    };
    req.Headers.Add("X-Requested-With", "XMLHttpRequest");
    var res = await client.SendAsync(req);
    Check("Unauthenticated email change returns 401",
        res.StatusCode == HttpStatusCode.Unauthorized, "status=" + (int)res.StatusCode);
}

// -----------------------------------------------------------------------------
// 5. Rate limiter trips the auth-register policy at the configured limit.
//    Registration body is deliberately malformed so no DB row is created even
//    on the allowed-through requests; we only care about status codes here.
// -----------------------------------------------------------------------------
{
    HttpStatusCode? firstRejection = null;
    int rejected = 0;
    for (int i = 0; i < 6; i++)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/register")
        {
            Content = JsonContent.Create(new { accountType = "unknown-x", email = "", password = "" })
        };
        req.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var res = await client.SendAsync(req);
        if (res.StatusCode == HttpStatusCode.TooManyRequests)
        {
            firstRejection ??= res.StatusCode;
            rejected++;
            Check("429 body carries RATE_LIMITED code (request " + i + ")",
                (await res.Content.ReadAsStringAsync()).Contains("RATE_LIMITED", StringComparison.Ordinal));
        }
    }
    Check("Register rate limiter eventually returns 429",
        firstRejection == HttpStatusCode.TooManyRequests,
        "rejected=" + rejected);
}

// -----------------------------------------------------------------------------
// 6. Rate limiter does NOT affect unrelated endpoints (e.g. categories).
// -----------------------------------------------------------------------------
{
    int allowed = 0;
    for (int i = 0; i < 10; i++)
    {
        var res = await client.GetAsync("/api/yeri/status");
        if (res.StatusCode != HttpStatusCode.TooManyRequests) allowed++;
    }
    Check("Non-auth endpoints are not affected by auth-register rate limit",
        allowed == 10, "allowed=" + allowed);
}

// -----------------------------------------------------------------------------
// 7. AntiCsrfMiddleware still blocks state-changing cookie requests without a
//    custom header / valid Origin. Public login path is intentionally exempt.
// -----------------------------------------------------------------------------
{
    var req = new HttpRequestMessage(HttpMethod.Put, "/api/auth/me/email")
    {
        Content = JsonContent.Create(new { newEmail = "y@example.com" })
    };
    // No X-Requested-With, no Origin, no Authorization header. Cookie-only is
    // the attack shape AntiCsrfMiddleware protects against.
    req.Headers.Add("Cookie", "X-Access-Token=" + IssueToken("1", "user"));
    var res = await client.SendAsync(req);
    Check("CSRF middleware blocks cookie-only email change without custom header",
        res.StatusCode == HttpStatusCode.Forbidden, "status=" + (int)res.StatusCode);
}

// -----------------------------------------------------------------------------
// 8. Health endpoints: live never touches dependencies; ready reports the
//    (deliberately unreachable) database as 503 without leaking details.
// -----------------------------------------------------------------------------
{
    var live = await client.GetAsync("/health/live");
    var liveBody = await live.Content.ReadAsStringAsync();
    Check("/health/live returns 200 JSON", live.StatusCode == HttpStatusCode.OK &&
        live.Content.Headers.ContentType?.MediaType == "application/json" && liveBody.Contains("\"Healthy\""),
        "status=" + (int)live.StatusCode + " body=" + liveBody);

    var ready = await client.GetAsync("/health/ready");
    var readyBody = await ready.Content.ReadAsStringAsync();
    Check("/health/ready returns 503 when the database is unreachable",
        ready.StatusCode == HttpStatusCode.ServiceUnavailable && readyBody.Contains("\"database\""),
        "status=" + (int)ready.StatusCode + " body=" + readyBody);
    Check("/health/ready does not leak exception text or server names",
        !readyBody.Contains("NoRealDb", StringComparison.OrdinalIgnoreCase) &&
        !readyBody.Contains("Exception", StringComparison.Ordinal) &&
        !readyBody.Contains("SqlClient", StringComparison.Ordinal), "body=" + readyBody);
}

Console.WriteLine();
Console.WriteLine(failures == 0
    ? "Backend stability checks passed."
    : $"Backend stability checks FAILED ({failures} failure(s)).");
return failures == 0 ? 0 : 1;

sealed class TestAccountActiveValidator : IAccountActiveValidator
{
    public Task<bool> IsActiveAsync(int userId, string? securityStamp, CancellationToken cancellationToken) => Task.FromResult(true);
}

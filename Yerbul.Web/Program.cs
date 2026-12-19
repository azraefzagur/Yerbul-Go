using Microsoft.AspNetCore.HttpOverrides;
using Yerbul.Web.Health;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Yerbul.Application.Services;
using Yerbul.Application.Workers;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Data;
using Yerbul.Infrastructure.Repositories;
using Yerbul.Web.Middleware;
using Yerbul.Web.Localization;
using Yerbul.Web.Security;
using Yerbul.Web.Services;
using Yerbul.Web.Services.Email;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<YeriRadiusSearchContextStore>();
builder.Services.AddSingleton<YeriConversationStore>();
builder.Services.AddSingleton<AdminJsonLocalizer>();
builder.Services.AddSingleton<BusinessPinProofService>();
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Keys")));

// 1. Dapper Connection Factory
builder.Services.AddSingleton<IDbConnectionFactory>(sp => 
    new DbConnectionFactory(builder.Configuration.GetConnectionString("DefaultConnection")!));
builder.Services.AddScoped<IAccountActiveValidator, SqlAccountActiveValidator>();

// 2. Repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<IProfileRepository, ProfileRepository>();
builder.Services.AddScoped<IBusinessRepository, BusinessRepository>();
builder.Services.AddScoped<IYeriRecommendationRepository, YeriRecommendationRepository>();
builder.Services.AddScoped<IBusinessFollowRepository, BusinessFollowRepository>();
builder.Services.AddScoped<IAdminBusinessRepository, AdminBusinessRepository>();
builder.Services.AddScoped<IAuthorizationHandler, ActiveAdminHandler>();
builder.Services.AddAuthorization(options => {
    options.AddPolicy("ActiveAdmin", policy => policy.RequireAuthenticatedUser()
        .RequireRole("admin").AddRequirements(new ActiveAdminRequirement()));
});
builder.Services.AddScoped<ILocationRepository, LocationRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<ITranslationQueueRepository, TranslationQueueRepository>();
builder.Services.AddScoped<IContentTranslationRepository, ContentTranslationRepository>();
builder.Services.AddScoped<IAIScoreRepository, AIScoreRepository>();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<ICampaignRepository, CampaignRepository>();
builder.Services.AddScoped<IUserBusinessVisitRepository, UserBusinessVisitRepository>();
// Add other repositories as needed

// 3. Application Services
builder.Services.AddScoped<YeriRecommendationService>();
builder.Services.AddScoped<SubscriptionEntitlementService>();
builder.Services.AddSingleton<SmartRecommendationScoringService>();
builder.Services.AddSingleton<YeriRankingService>();
builder.Services.AddHttpClient<BusinessAddressGeocoder>();
builder.Services.AddHttpClient<GeminiAIClient>();
builder.Services.AddHttpClient("RoutePreview", client => client.Timeout = TimeSpan.FromSeconds(8));
builder.Services.AddScoped<IRoutingProvider, OsrmRoutingProvider>();
builder.Services.AddSingleton<YeriModelStatus>();
if (builder.Configuration["AI:Provider"]?.Equals("Ollama", StringComparison.OrdinalIgnoreCase) == true)
{
    void ConfigureOllama(HttpClient client)
    {
        var endpoint = builder.Configuration["Ollama:Endpoint"] ?? "http://localhost:11434";
        client.BaseAddress = new Uri(endpoint.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("Ollama:TimeoutSeconds", 60));
    }
    builder.Services.AddHttpClient<IAIClient, OllamaAIClient>(ConfigureOllama);
    builder.Services.AddHttpClient("YeriOllamaWarmup", client =>
    {
        ConfigureOllama(client);
        client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("Ollama:WarmupTimeoutSeconds", 120));
    });
    builder.Services.AddHostedService<YeriModelWarmupService>();
}
else
{
    builder.Services.AddHttpClient<IAIClient, GeminiAIClient>();
}

builder.Services.AddScoped(sp => new ReviewAIScoringService(
    sp.GetRequiredService<IReviewRepository>(),
    sp.GetRequiredService<IAIScoreRepository>(),
    sp.GetRequiredService<IAIClient>(),
    sp.GetRequiredService<ILogger<ReviewAIScoringService>>()));
builder.Services.AddScoped<MenuService>();

// 4. Hosted Services (Workers)
if (builder.Configuration.GetValue<bool>("Workers:Translation:Enabled"))
{
    builder.Services.AddHostedService<TranslationWorkerService>();
}

// Execution Phase 3: transactional email (outbox + MailKit SMTP). Disabled by
// default; see docs/EMAIL_INFRASTRUCTURE.md. When enabled, invalid settings
// stop startup with a clear message (options are validated on start).
builder.Services.AddYerbulEmail(builder.Configuration);
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddScoped<EmailVerificationService>();
builder.Services.AddYerbulHealthChecks(builder.Configuration);

// Behind a TLS-terminating reverse proxy (deploy/README.md) the app must read
// X-Forwarded-For / X-Forwarded-Proto, or every request looks like it comes
// from the proxy: IP rate limits would then throttle all users together and
// Request.IsHttps would be false. Off by default; only listed proxies are trusted.
var reverseProxyEnabled = builder.Configuration.GetValue("ReverseProxy:Enabled", false);
if (reverseProxyEnabled)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        foreach (var network in (builder.Configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? Array.Empty<string>()).Where(v => !string.IsNullOrWhiteSpace(v)))
        {
            var parts = network.Split('/', 2);
            options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(
                System.Net.IPAddress.Parse(parts[0]), parts.Length == 2 ? int.Parse(parts[1]) : 32));
        }
        foreach (var proxy in (builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? Array.Empty<string>()).Where(v => !string.IsNullOrWhiteSpace(v)))
            options.KnownProxies.Add(System.Net.IPAddress.Parse(proxy));
    });
}

// Phase 1 (F-RATE-01): named rate-limit policies for authentication endpoints.
// Configured via the `AuthRateLimiting` section with safe defaults. The policies
// are also reusable by future password-reset / email-verification endpoints.
//
// Client-identity rules:
//   - Anonymous (login, register, forgot-password) policies key on the remote
//     IP taken from HttpContext.Connection.RemoteIpAddress. The server does NOT
//     trust X-Forwarded-For; a reverse proxy must terminate TLS and set
//     ASPNETCORE_FORWARDEDHEADERS_ENABLED + a whitelist.
//   - Authenticated policies (password change) key on the user id claim so that
//     a shared NAT does not punish unrelated users.
var rateSection = builder.Configuration.GetSection("AuthRateLimiting");
int loginPerMinute          = rateSection.GetValue<int?>("LoginPerMinutePerIp")         ?? 10;
int registerPerMinute       = rateSection.GetValue<int?>("RegisterPerMinutePerIp")      ?? 5;
int passwordChangePerMinute = rateSection.GetValue<int?>("PasswordChangePerMinutePerUser") ?? 5;
int queueLimit              = rateSection.GetValue<int?>("QueueLimit") ?? 0;

static string AnonKey(HttpContext ctx)
{
    var ip = ctx.Connection.RemoteIpAddress;
    if (ip is null) return "unknown";
    if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
    return ip.ToString();
}

static string AuthKey(HttpContext ctx) =>
    ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? ctx.User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
        ?? AnonKey(ctx);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        var payload = JsonSerializer.Serialize(new {
            code = "RATE_LIMITED",
            message = "Çok fazla istek gönderildi. Lütfen biraz sonra tekrar deneyin."
        });
        await context.HttpContext.Response.WriteAsync(payload, token);
    };

    options.AddPolicy("auth-login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(AnonKey(httpContext), _ => new FixedWindowRateLimiterOptions {
            PermitLimit = loginPerMinute, Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst, QueueLimit = queueLimit, AutoReplenishment = true
        }));

    options.AddPolicy("auth-register", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(AnonKey(httpContext), _ => new FixedWindowRateLimiterOptions {
            PermitLimit = registerPerMinute, Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst, QueueLimit = queueLimit, AutoReplenishment = true
        }));

    options.AddPolicy("auth-password", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(AuthKey(httpContext), _ => new FixedWindowRateLimiterOptions {
            PermitLimit = passwordChangePerMinute, Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst, QueueLimit = queueLimit, AutoReplenishment = true
        }));

    // Anonymous sensitive endpoints: POST /api/auth/password/forgot and
    // /api/auth/password/reset (and future email-verification endpoints).
    options.AddPolicy("auth-sensitive", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(AnonKey(httpContext), _ => new FixedWindowRateLimiterOptions {
            PermitLimit = loginPerMinute, Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst, QueueLimit = queueLimit, AutoReplenishment = true
        }));
});

// 5. JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["Secret"];

// Phase 0.1 (F-SEC-01): fail-fast when the JWT signing key is missing or too
// weak. The secret must be supplied via User Secrets (development) or the
// JwtSettings__Secret environment variable (production). Never fall back to
// a hardcoded default: a predictable signing key lets anyone forge tokens.
if (string.IsNullOrWhiteSpace(secretKey) ||
    Encoding.UTF8.GetByteCount(secretKey) < 32)
{
    throw new InvalidOperationException(
        "JwtSettings:Secret is not configured or is shorter than 32 bytes. " +
        "Set it via `dotnet user-secrets set \"JwtSettings:Secret\" <value>` " +
        "in development, or the JwtSettings__Secret environment variable in production. " +
        "See docs/SECURE_CONFIGURATION.md.");
}

// Gemini is optional: only require the API key when the active AI provider is
// Gemini. Ollama-only deployments must not demand a Gemini key.
var aiProvider = builder.Configuration["AI:Provider"];
if (string.Equals(aiProvider, "Gemini", StringComparison.OrdinalIgnoreCase) &&
    string.IsNullOrWhiteSpace(builder.Configuration["GeminiSettings:ApiKey"]))
{
    throw new InvalidOperationException(
        "AI:Provider is set to Gemini but GeminiSettings:ApiKey is not configured. " +
        "Set it via User Secrets in development or the GeminiSettings__ApiKey " +
        "environment variable in production. See docs/SECURE_CONFIGURATION.md.");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!))
    };
    
    // Cookie and Authorization Bearer header support for JWT
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var claim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? context.Principal?.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            if (!int.TryParse(claim, out var userId)) { context.Fail("Invalid account."); return; }
            var stamp = context.Principal?.FindFirstValue(SqlAccountActiveValidator.SecurityStampClaim);
            var active = await context.HttpContext.RequestServices.GetRequiredService<IAccountActiveValidator>()
                .IsActiveAsync(userId, stamp, context.HttpContext.RequestAborted);
            if (!active) context.Fail("Account inactive or session revoked.");
        },
        OnMessageReceived = context =>
        {
            // 1. Standard Authorization header (Bearer <token>) for external API clients
            if (context.Request.Headers.TryGetValue("Authorization", out var authHeader) && 
                !string.IsNullOrWhiteSpace(authHeader))
            {
                var headerVal = authHeader.ToString();
                if (headerVal.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    context.Token = headerVal.Substring("Bearer ".Length).Trim();
                    return Task.CompletedTask;
                }
            }

            // 2. HttpOnly Cookie support for web frontend
            if (context.Request.Cookies.TryGetValue("X-Access-Token", out var cookieToken) &&
                !string.IsNullOrWhiteSpace(cookieToken))
            {
                context.Token = cookieToken.Trim();
            }
            return Task.CompletedTask;
        },
        // Phase 1 (F-LOG-01): structured logging via ILogger. We log the path
        // and the exception type only; we never log the token value, request
        // body, cookies, or headers that might carry credentials.
        OnAuthenticationFailed = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>().CreateLogger("Yerbul.Auth.Jwt");
            logger.LogDebug("JWT authentication failed for {Path}: {ExceptionType}",
                context.Request.Path, context.Exception.GetType().Name);
            return Task.CompletedTask;
        },
        OnChallenge = context =>
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>().CreateLogger("Yerbul.Auth.Jwt");
            logger.LogDebug("JWT challenge issued for {Path}: {Error}",
                context.Request.Path, context.Error);
            return Task.CompletedTask;
        }
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (reverseProxyEnabled) app.UseForwardedHeaders();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<AntiCsrfMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Health probes call plain HTTP inside the container network; never redirect them.
app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/health"), branch => branch.UseHttpsRedirection());
app.UseDefaultFiles();
var provider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
provider.Mappings[".glb"] = "model/gltf-binary";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = provider
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Phase 1 rate limiter must sit after authentication so that per-user keys
// resolve correctly for authenticated policies.
app.UseRateLimiter();

// Map API Controllers and MVC Views
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapYerbulHealthChecks();

// Phase 1 (F-CONFIG-01): unknown /api/* paths must return a JSON 404 rather
// than fall through to index.html. MapFallback with a route template produces
// an endpoint with the lowest priority, so real controller routes
// (/api/auth/me, /api/businesses/{id}, …) still win when they match.
app.MapFallback("/api/{**_apiRest}", async ctx =>
{
    ctx.Response.StatusCode = StatusCodes.Status404NotFound;
    ctx.Response.ContentType = "application/json; charset=utf-8";
    await ctx.Response.WriteAsync(JsonSerializer.Serialize(new {
        code = "API_ENDPOINT_NOT_FOUND",
        message = "İstenen API uç noktası bulunamadı."
    }));
});

// SPA fallback for everything else. Routed after the API fallback so the two
// never collide.
app.MapFallbackToFile("index.html");

app.Run();

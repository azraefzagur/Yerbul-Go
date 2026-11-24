using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Yerbul.Application.Services;
using Yerbul.Application.Workers;
using Yerbul.Domain.Interfaces;
using Yerbul.Infrastructure.Data;
using Yerbul.Infrastructure.Repositories;
using Yerbul.Web.Middleware;
using Yerbul.Web.Localization;
using Yerbul.Web.Security;
using Yerbul.Web.Services;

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

// 2. Repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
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
builder.Services.AddSingleton<SmartRecommendationScoringService>();
builder.Services.AddSingleton<YeriRankingService>();
builder.Services.AddHttpClient<BusinessAddressGeocoder>();
builder.Services.AddHttpClient<GeminiAIClient>();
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

builder.Services.AddScoped<BusinessService>();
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

// 5. JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["Secret"];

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
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine($"[DEBUG-JWT] OnAuthenticationFailed: Path={context.Request.Path}, Exception={context.Exception.GetType().Name} - {context.Exception.Message}");
            return Task.CompletedTask;
        },
        OnChallenge = context =>
        {
            Console.WriteLine($"[DEBUG-JWT] OnChallenge: Path={context.Request.Path}, Error={context.Error}, ErrorDescription={context.ErrorDescription}");
            return Task.CompletedTask;
        }
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<AntiCsrfMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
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

// Map API Controllers and MVC Views
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapFallbackToFile("index.html");

app.Run();

using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Yerbul.Application.Email;
using Yerbul.Domain.Email;
using Yerbul.Infrastructure.Email;

namespace Yerbul.Web.Services.Email;

public static class EmailServiceRegistration {
    /// <summary>
    /// Registers the transactional email infrastructure. With Email:Enabled=false
    /// (the default) every service still resolves, enqueue reports Disabled and
    /// no worker runs, so existing features keep working unchanged.
    /// </summary>
    public static IServiceCollection AddYerbulEmail(this IServiceCollection services, IConfiguration configuration) {
        var section = configuration.GetSection(EmailOptions.SectionName);
        services.AddOptions<EmailOptions>().Bind(section).ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();
        services.TryAddSingleton(TimeProvider.System);

        services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();
        services.AddSingleton<IEmailService, SmtpEmailService>();
        services.AddSingleton<ISensitivePayloadProtector, DataProtectionSensitivePayloadProtector>();
        services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();
        services.AddScoped<IEmailOutboxService, EmailOutboxService>();
        services.AddScoped<EmailOutboxProcessor>();
        services.AddScoped<TransactionalEmailNotifier>();

        var options = section.Get<EmailOptions>() ?? new EmailOptions();
        if (options.IsDeliveryEnabled && options.Outbox.WorkerEnabled)
            services.AddHostedService<EmailOutboxWorker>();
        return services;
    }
}

/// <summary>
/// Encrypts sensitive outbox parameters (token-bearing action URLs) with the
/// application's ASP.NET Core Data Protection key ring. The payload carries
/// its own expiry; after it, or if the key ring is lost, decryption fails and
/// the worker cancels the message instead of sending a stale link.
/// </summary>
public sealed class DataProtectionSensitivePayloadProtector : ISensitivePayloadProtector {
    public const string Purpose = "Yerbul.Email.Outbox.SensitivePayload.v1";
    private readonly ITimeLimitedDataProtector _protector;

    public DataProtectionSensitivePayloadProtector(IDataProtectionProvider provider) =>
        _protector = provider.CreateProtector(Purpose).ToTimeLimitedDataProtector();

    public string Protect(string plaintext, DateTimeOffset expiresAt) => _protector.Protect(plaintext, expiresAt);

    public bool TryUnprotect(string protectedValue, out string plaintext) {
        try {
            plaintext = _protector.Unprotect(protectedValue, out _);
            return true;
        } catch (CryptographicException) {
            plaintext = string.Empty;
            return false;
        }
    }
}

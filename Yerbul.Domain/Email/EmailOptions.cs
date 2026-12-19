namespace Yerbul.Domain.Email;

/// <summary>Which SMTP target the application talks to.</summary>
public enum EmailProvider {
    /// <summary>No delivery. Enqueue calls report <c>Disabled</c>, never success.</summary>
    Disabled = 0,
    /// <summary>Local Mailpit SMTP sink (development only, loopback host required).</summary>
    Mailpit = 1,
    /// <summary>Authenticated production SMTP relay (Brevo). TLS required.</summary>
    Brevo = 2
}

public enum EmailTransportSecurity {
    /// <summary>Plain SMTP. Only accepted for the loopback Mailpit sink.</summary>
    None = 0,
    /// <summary>Upgrade with STARTTLS; fail if the server does not offer it.</summary>
    StartTls = 1,
    /// <summary>Implicit TLS from the first byte (usually port 465).</summary>
    SslOnConnect = 2
}

/// <summary>Strongly typed <c>Email</c> configuration section.</summary>
public sealed class EmailOptions {
    public const string SectionName = "Email";

    public bool Enabled { get; set; }
    public EmailProvider Provider { get; set; } = EmailProvider.Disabled;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 1025;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string SenderName { get; set; } = "YerBulGo";
    public string SenderAddress { get; set; } = string.Empty;
    public string? ReplyToAddress { get; set; }
    /// <summary>Optional support contact shown in the footer. Never invented: omitted when empty.</summary>
    public string? SupportAddress { get; set; }
    public EmailTransportSecurity Security { get; set; } = EmailTransportSecurity.None;
    public int ConnectionTimeoutSeconds { get; set; } = 15;
    /// <summary>Retries after the first attempt. Total attempts = MaxRetryCount + 1.</summary>
    public int MaxRetryCount { get; set; } = 5;
    /// <summary>Base delay; doubles after each failed attempt.</summary>
    public int RetryDelaySeconds { get; set; } = 60;
    public int MaxRetryDelaySeconds { get; set; } = 3600;
    /// <summary>Public application URL used for links in emails, e.g. https://www.example.org.</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;
    /// <summary>Optional public HTTPS logo URL. When empty the logo is embedded (CID).</summary>
    public string? LogoUrl { get; set; }
    public string DefaultLanguage { get; set; } = "tr";
    public EmailOutboxOptions Outbox { get; set; } = new();

    /// <summary>True only when delivery is explicitly switched on with a real provider.</summary>
    public bool IsDeliveryEnabled => Enabled && Provider != EmailProvider.Disabled;

    public int MaxAttempts => MaxRetryCount + 1;
}

public sealed class EmailOutboxOptions {
    public bool WorkerEnabled { get; set; } = true;
    public int BatchSize { get; set; } = 10;
    public int PollIntervalSeconds { get; set; } = 10;
    /// <summary>How long a claimed message stays reserved for one worker.</summary>
    public int LeaseSeconds { get; set; } = 600;
    public int RetentionDays { get; set; } = 30;
    public int CleanupIntervalMinutes { get; set; } = 60;
    /// <summary>Upper bound for the lifetime of authentication messages.</summary>
    public int MaxSensitiveLifetimeMinutes { get; set; } = 1440;
}

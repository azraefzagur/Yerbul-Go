using System.Net;

namespace Yerbul.Domain.Email;

/// <summary>
/// Pure validation of <see cref="EmailOptions"/>. Returns human-readable
/// errors that name the setting but never echo secret values.
/// </summary>
public static class EmailOptionsValidation {
    public static IReadOnlyList<string> Validate(EmailOptions o, bool isProduction) {
        var errors = new List<string>();
        if (!o.Enabled) {
            // Disabled is always a valid state. Provider/host are ignored.
            return errors;
        }
        if (o.Provider == EmailProvider.Disabled)
            errors.Add("Email:Enabled is true but Email:Provider is Disabled. Choose Mailpit or Brevo, or set Email:Enabled=false.");
        if (string.IsNullOrWhiteSpace(o.Host))
            errors.Add("Email:Host is required when email delivery is enabled.");
        if (o.Port is < 1 or > 65535)
            errors.Add("Email:Port must be between 1 and 65535.");
        if (!EmailAddressRules.IsValid(o.SenderAddress))
            errors.Add("Email:SenderAddress must be a valid email address.");
        if (string.IsNullOrWhiteSpace(o.SenderName) || o.SenderName.Length > 100 || HasLineBreak(o.SenderName))
            errors.Add("Email:SenderName is required (max 100 characters, single line).");
        if (!string.IsNullOrWhiteSpace(o.ReplyToAddress) && !EmailAddressRules.IsValid(o.ReplyToAddress))
            errors.Add("Email:ReplyToAddress must be a valid email address when set.");
        if (!string.IsNullOrWhiteSpace(o.SupportAddress) && !EmailAddressRules.IsValid(o.SupportAddress))
            errors.Add("Email:SupportAddress must be a valid email address when set.");
        if (o.ConnectionTimeoutSeconds is < 1 or > 120)
            errors.Add("Email:ConnectionTimeoutSeconds must be between 1 and 120.");
        if (o.MaxRetryCount is < 0 or > 10)
            errors.Add("Email:MaxRetryCount must be between 0 and 10.");
        if (o.RetryDelaySeconds is < 1 or > 86400)
            errors.Add("Email:RetryDelaySeconds must be between 1 and 86400.");
        if (o.MaxRetryDelaySeconds < o.RetryDelaySeconds || o.MaxRetryDelaySeconds > 86400)
            errors.Add("Email:MaxRetryDelaySeconds must be >= RetryDelaySeconds and <= 86400.");
        if (o.DefaultLanguage is not ("tr" or "en" or "ar"))
            errors.Add("Email:DefaultLanguage must be tr, en or ar.");

        if (!Uri.TryCreate(o.PublicBaseUrl, UriKind.Absolute, out var baseUri) ||
            (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment)) {
            errors.Add("Email:PublicBaseUrl must be an absolute http(s) URL without query or fragment.");
        } else if (isProduction && (baseUri.Scheme != Uri.UriSchemeHttps || IsLoopback(baseUri.Host))) {
            errors.Add("Email:PublicBaseUrl must be a public https URL in production.");
        }
        if (!string.IsNullOrWhiteSpace(o.LogoUrl) &&
            (!Uri.TryCreate(o.LogoUrl, UriKind.Absolute, out var logoUri) || logoUri.Scheme != Uri.UriSchemeHttps || IsLoopback(logoUri.Host)))
            errors.Add("Email:LogoUrl must be a public https URL when set (leave empty to embed the logo).");

        var outbox = o.Outbox ?? new EmailOutboxOptions();
        if (outbox.BatchSize is < 1 or > 100)
            errors.Add("Email:Outbox:BatchSize must be between 1 and 100.");
        if (outbox.PollIntervalSeconds is < 1 or > 3600)
            errors.Add("Email:Outbox:PollIntervalSeconds must be between 1 and 3600.");
        if (outbox.RetentionDays is < 1 or > 3650)
            errors.Add("Email:Outbox:RetentionDays must be between 1 and 3650.");
        if (outbox.CleanupIntervalMinutes is < 1 or > 10080)
            errors.Add("Email:Outbox:CleanupIntervalMinutes must be between 1 and 10080.");
        if (outbox.MaxSensitiveLifetimeMinutes is < 5 or > 10080)
            errors.Add("Email:Outbox:MaxSensitiveLifetimeMinutes must be between 5 and 10080.");
        // Each claimed message is sent sequentially; one SMTP send is bounded by
        // three timeout periods (connect/auth/send). The lease must outlive a batch.
        var minimumLease = Math.Max(30, outbox.BatchSize * o.ConnectionTimeoutSeconds * 3);
        if (outbox.LeaseSeconds < minimumLease || outbox.LeaseSeconds > 86400)
            errors.Add($"Email:Outbox:LeaseSeconds must be between {minimumLease} (BatchSize x ConnectionTimeoutSeconds x 3) and 86400.");

        switch (o.Provider) {
            case EmailProvider.Mailpit:
                if (isProduction)
                    errors.Add("Email:Provider=Mailpit is a local test sink and is not allowed in production.");
                if (!IsLoopback(o.Host) && !IsLocalServiceName(o.Host))
                    errors.Add("Email:Provider=Mailpit requires a loopback Email:Host (localhost / 127.0.0.1 / ::1) or a single-label container name such as mailpit.");
                break;
            case EmailProvider.Brevo:
                if (string.IsNullOrWhiteSpace(o.Username) || string.IsNullOrWhiteSpace(o.Password))
                    errors.Add("Email:Provider=Brevo requires Email:Username and Email:Password (User Secrets or Email__Username / Email__Password environment variables).");
                if (o.Security == EmailTransportSecurity.None)
                    errors.Add("Email:Provider=Brevo requires Email:Security StartTls or SslOnConnect.");
                if (IsLoopback(o.Host))
                    errors.Add("Email:Provider=Brevo must not point at a loopback host.");
                break;
        }
        return errors;
    }

    public static bool IsLoopback(string? host) {
        if (string.IsNullOrWhiteSpace(host)) return false;
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;
        return IPAddress.TryParse(host.Trim('[', ']'), out var ip) && IPAddress.IsLoopback(ip);
    }

    /// <summary>
    /// A dot-less host name such as "mailpit" only resolves inside a local
    /// network (Docker Compose service names), never on the internet.
    /// </summary>
    public static bool IsLocalServiceName(string? host) =>
        !string.IsNullOrWhiteSpace(host) && !host.Contains('.') && !host.Contains(':') &&
        host.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    private static bool HasLineBreak(string value) => value.Contains('\r') || value.Contains('\n');
}

public static class EmailAddressRules {
    /// <summary>
    /// Conservative single-address check: no display name, no header
    /// injection characters, no whitespace, at most 320 characters and a dot
    /// in the domain part.
    /// </summary>
    public static bool IsValid(string? address) {
        if (string.IsNullOrWhiteSpace(address) || address.Length > 320) return false;
        if (address.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '<' or '>' or ',' or ';' or '"' or '(' or ')')) return false;
        try {
            var parsed = new System.Net.Mail.MailAddress(address);
            if (!string.Equals(parsed.Address, address, StringComparison.Ordinal)) return false;
            var at = address.LastIndexOf('@');
            if (at <= 0 || at > 64) return false;
            var domain = address[(at + 1)..];
            return domain.Contains('.') && !domain.StartsWith('.') && !domain.EndsWith('.') && !domain.Contains("..");
        } catch (FormatException) {
            return false;
        }
    }

    /// <summary>Masks an address for logs: "ay***@example.org".</summary>
    public static string Mask(string? address) {
        if (string.IsNullOrEmpty(address)) return "(none)";
        var at = address.LastIndexOf('@');
        if (at <= 0) return "***";
        var local = address[..at];
        return (local.Length <= 2 ? local[..1] : local[..2]) + "***" + address[at..];
    }
}

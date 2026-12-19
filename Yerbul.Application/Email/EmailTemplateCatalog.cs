using Yerbul.Domain.Email;

namespace Yerbul.Application.Email;

/// <summary>How a template's primary button gets its URL.</summary>
public enum EmailLinkKind {
    None,
    /// <summary>A fixed path under Email:PublicBaseUrl (non-sensitive).</summary>
    AppPath,
    /// <summary>The caller-supplied ActionUrl parameter (sensitive, token-bearing).</summary>
    ActionUrl
}

public sealed record EmailTemplateDefinition(
    EmailTemplateKind Kind,
    IReadOnlyList<string> Required,
    IReadOnlyList<string> Optional,
    IReadOnlyList<string> Sensitive,
    EmailLinkKind Link,
    string? AppPath = null,
    IReadOnlyList<string>? DateParameters = null,
    IReadOnlyList<string>? DateTimeParameters = null) {

    /// <summary>Authentication messages must expire and must carry their link encrypted.</summary>
    public bool RequiresExpiry => Sensitive.Count > 0;
    public IEnumerable<string> AllParameters => Required.Concat(Optional);
}

/// <summary>
/// Single source of truth for template parameters. Parameter names:
/// CustomerName, BusinessName, ActionUrl, ExpirationMinutes, ApplicationDate,
/// RejectionReason, SuspensionReason, SubscriptionEndDate, ChangedAt, NewEmail.
/// Dates are passed as ISO-8601 UTC strings and formatted per language in
/// Turkey time by the renderer.
/// </summary>
public static class EmailTemplateCatalog {
    public const string CustomerName = "CustomerName";
    public const string BusinessName = "BusinessName";
    public const string ActionUrl = "ActionUrl";
    public const string ExpirationMinutes = "ExpirationMinutes";
    public const string ApplicationDate = "ApplicationDate";
    public const string RejectionReason = "RejectionReason";
    public const string SuspensionReason = "SuspensionReason";
    public const string SubscriptionEndDate = "SubscriptionEndDate";
    public const string ChangedAt = "ChangedAt";
    public const string NewEmail = "NewEmail";

    public static readonly IReadOnlyList<string> SupportedLanguages = new[] { "tr", "en", "ar" };

    private static readonly string[] None = Array.Empty<string>();
    private static readonly string[] Name = { CustomerName };

    private static readonly Dictionary<EmailTemplateKind, EmailTemplateDefinition> Definitions = new[] {
        new EmailTemplateDefinition(EmailTemplateKind.WelcomeEmail, None, Name, None, EmailLinkKind.AppPath, "/"),
        new EmailTemplateDefinition(EmailTemplateKind.EmailVerification, new[] { ActionUrl, ExpirationMinutes }, Name, new[] { ActionUrl }, EmailLinkKind.ActionUrl),
        new EmailTemplateDefinition(EmailTemplateKind.PasswordReset, new[] { ActionUrl, ExpirationMinutes }, Name, new[] { ActionUrl }, EmailLinkKind.ActionUrl),
        new EmailTemplateDefinition(EmailTemplateKind.PasswordChanged, new[] { ChangedAt }, Name, None, EmailLinkKind.None,
            DateTimeParameters: new[] { ChangedAt }),
        new EmailTemplateDefinition(EmailTemplateKind.EmailChangeVerification, new[] { NewEmail, ActionUrl, ExpirationMinutes }, Name, new[] { ActionUrl }, EmailLinkKind.ActionUrl),
        new EmailTemplateDefinition(EmailTemplateKind.EmailChanged, new[] { NewEmail, ChangedAt }, Name, None, EmailLinkKind.None,
            DateTimeParameters: new[] { ChangedAt }),
        new EmailTemplateDefinition(EmailTemplateKind.BusinessRegistrationReceived, new[] { BusinessName, ApplicationDate }, Name, None, EmailLinkKind.None,
            DateParameters: new[] { ApplicationDate }),
        new EmailTemplateDefinition(EmailTemplateKind.BusinessApproved, new[] { BusinessName }, Name, None, EmailLinkKind.AppPath, "/business-profile"),
        new EmailTemplateDefinition(EmailTemplateKind.BusinessRejected, new[] { BusinessName, RejectionReason }, Name, None, EmailLinkKind.None),
        new EmailTemplateDefinition(EmailTemplateKind.BusinessSuspended, new[] { BusinessName, SuspensionReason }, Name, None, EmailLinkKind.None),
        new EmailTemplateDefinition(EmailTemplateKind.PremiumActivated, new[] { SubscriptionEndDate }, Name, None, EmailLinkKind.AppPath, "/profile",
            DateParameters: new[] { SubscriptionEndDate }),
        new EmailTemplateDefinition(EmailTemplateKind.PremiumExpiring, new[] { SubscriptionEndDate }, Name, None, EmailLinkKind.AppPath, "/profile",
            DateParameters: new[] { SubscriptionEndDate }),
        new EmailTemplateDefinition(EmailTemplateKind.PremiumExpired, new[] { SubscriptionEndDate }, Name, None, EmailLinkKind.AppPath, "/profile",
            DateParameters: new[] { SubscriptionEndDate }),
    }.ToDictionary(d => d.Kind);

    public static IReadOnlyCollection<EmailTemplateDefinition> All => Definitions.Values;

    public static EmailTemplateDefinition Get(EmailTemplateKind kind) =>
        Definitions.TryGetValue(kind, out var definition)
            ? definition
            : throw new EmailTemplateException($"Unknown email template '{kind}'.");

    public static bool TryParse(string? key, out EmailTemplateKind kind) =>
        Enum.TryParse(key, ignoreCase: false, out kind) && Definitions.ContainsKey(kind);

    /// <summary>Maps any input (e.g. "tr-TR", "AR", null) to tr / en / ar.</summary>
    public static string NormalizeLanguage(string? language, string fallback = "tr") {
        if (!string.IsNullOrWhiteSpace(language)) {
            var primary = language.Trim().Split('-', '_')[0].ToLowerInvariant();
            if (SupportedLanguages.Contains(primary)) return primary;
        }
        return SupportedLanguages.Contains(fallback) ? fallback : "tr";
    }
}

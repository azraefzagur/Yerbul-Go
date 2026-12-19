using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Utils;
using Yerbul.Domain.Email;

namespace Yerbul.Infrastructure.Email;

/// <summary>
/// MailKit SMTP implementation of <see cref="IEmailService"/>. One connection
/// per message keeps the failure model simple; the outbox worker is the only
/// caller and sends sequentially.
///
/// Logging rules: never log credentials, message bodies, action URLs or full
/// recipient addresses (addresses are masked).
/// </summary>
public sealed class SmtpEmailService : IEmailService {
    private readonly IOptionsMonitor<EmailOptions> _options;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IOptionsMonitor<EmailOptions> options, ILogger<SmtpEmailService> logger) {
        _options = options;
        _logger = logger;
    }

    public async Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken cancellationToken) {
        var options = _options.CurrentValue;
        if (!options.IsDeliveryEnabled) {
            _logger.LogWarning("Email {MessageId} not sent: delivery is disabled.", message.MessageId);
            return EmailSendResult.Disabled();
        }
        if (!EmailAddressRules.IsValid(message.ToAddress))
            return EmailSendResult.Permanent("Invalid recipient address format.");

        MimeMessage mime;
        try {
            mime = BuildMimeMessage(message, options);
        } catch (Exception ex) when (ex is ParseException or ArgumentException or FormatException) {
            return EmailSendResult.Permanent("Message could not be built: " + ex.GetType().Name);
        }

        var timeout = TimeSpan.FromSeconds(options.ConnectionTimeoutSeconds);
        // MailKit applies Timeout per network operation; the linked token bounds the
        // whole connect + authenticate + send sequence as well.
        using var overall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        overall.CancelAfter(timeout * 3);
        using var client = new SmtpClient { Timeout = (int)timeout.TotalMilliseconds };
        try {
            await client.ConnectAsync(options.Host, options.Port, MapSecurity(options.Security), overall.Token);
            if (!string.IsNullOrEmpty(options.Username))
                await client.AuthenticateAsync(options.Username, options.Password ?? string.Empty, overall.Token);
            var response = await client.SendAsync(mime, overall.Token);
            try { await client.DisconnectAsync(true, overall.Token); }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested) {
                // The server already accepted the message; a failed QUIT changes nothing.
                _logger.LogDebug("SMTP disconnect after send failed: {ExceptionType}", ex.GetType().Name);
            }
            _logger.LogInformation("Email {MessageId} ({Template}) accepted by SMTP server {Host} for {Recipient}.",
                message.MessageId, message.TemplateKey, options.Host, EmailAddressRules.Mask(message.ToAddress));
            return EmailSendResult.Accepted(Truncate(SanitizeResponse(response), 256));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            throw; // host shutdown: outcome unknown, the lease decides what happens next
        }
        catch (OperationCanceledException) {
            return Transient(message, "SMTP operation timed out.");
        }
        catch (TimeoutException) {
            return Transient(message, "SMTP operation timed out.");
        }
        catch (AuthenticationException) {
            return Transient(message, "SMTP authentication failed. Check Email:Username / Email:Password.");
        }
        catch (SmtpCommandException ex) {
            var detail = $"SMTP {(int)ex.StatusCode} {ex.ErrorCode}.";
            var permanent = (int)ex.StatusCode >= 500 &&
                ex.ErrorCode is SmtpErrorCode.RecipientNotAccepted or SmtpErrorCode.MessageNotAccepted;
            if (permanent) {
                _logger.LogWarning("Email {MessageId} permanently rejected: {Detail}", message.MessageId, detail);
                return EmailSendResult.Permanent(detail);
            }
            return Transient(message, detail);
        }
        catch (SslHandshakeException) {
            return Transient(message, "TLS handshake with the SMTP server failed.");
        }
        catch (SmtpProtocolException) {
            return Transient(message, "SMTP protocol error.");
        }
        catch (SocketException ex) {
            return Transient(message, $"SMTP connection failed ({ex.SocketErrorCode}).");
        }
        catch (IOException) {
            return Transient(message, "SMTP connection was interrupted.");
        }
        catch (Exception ex) {
            return Transient(message, "Unexpected SMTP failure: " + ex.GetType().Name);
        }
    }

    private EmailSendResult Transient(EmailMessage message, string error) {
        _logger.LogWarning("Email {MessageId} ({Template}) not accepted: {Error}", message.MessageId, message.TemplateKey, error);
        return EmailSendResult.Transient(error);
    }

    internal static MimeMessage BuildMimeMessage(EmailMessage message, EmailOptions options) {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(options.SenderName, options.SenderAddress));
        if (!string.IsNullOrWhiteSpace(options.ReplyToAddress))
            mime.ReplyTo.Add(MailboxAddress.Parse(options.ReplyToAddress));
        mime.To.Add(new MailboxAddress(message.ToName ?? string.Empty, message.ToAddress));
        mime.Subject = message.Subject;
        mime.Date = DateTimeOffset.UtcNow;
        var domain = options.SenderAddress[(options.SenderAddress.LastIndexOf('@') + 1)..];
        // Same outbox id => same Message-ID on every retry, so receivers can de-duplicate.
        mime.MessageId = $"{message.MessageId:N}@{domain}";
        mime.Headers.Add("Auto-Submitted", "auto-generated");
        mime.Headers.Add("X-Auto-Response-Suppress", "All");
        mime.Headers.Add(HeaderId.ContentLanguage, message.Language);

        var builder = new BodyBuilder { TextBody = message.TextBody, HtmlBody = message.HtmlBody };
        foreach (var resource in message.InlineResources) {
            var entity = builder.LinkedResources.Add(resource.FileName, resource.Content, ContentType.Parse(resource.MediaType));
            entity.ContentId = resource.ContentId;
            entity.ContentDisposition = new ContentDisposition(ContentDisposition.Inline) { FileName = resource.FileName };
        }
        mime.Body = builder.ToMessageBody();
        foreach (var part in mime.BodyParts.OfType<TextPart>())
            part.ContentType.Charset = "utf-8";
        return mime;
    }

    private static SecureSocketOptions MapSecurity(EmailTransportSecurity security) => security switch {
        EmailTransportSecurity.StartTls => SecureSocketOptions.StartTls,
        EmailTransportSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        _ => SecureSocketOptions.None
    };

    private static string SanitizeResponse(string? response) =>
        new string((response ?? string.Empty).Where(c => !char.IsControl(c)).ToArray()).Trim();

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}

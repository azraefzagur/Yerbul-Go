# Transactional Email Infrastructure (Execution Phase 3)

Companion to [`COMPLETION_ROADMAP.md`](./COMPLETION_ROADMAP.md) (technical §2),
[`SECURE_CONFIGURATION.md`](./SECURE_CONFIGURATION.md) and
[`BACKEND_STABILITY_AND_SECURITY.md`](./BACKEND_STABILITY_AND_SECURITY.md).

YerBulGo sends transactional email through a SQL Server **outbox** and a
background **worker** that delivers over SMTP with MailKit. Locally the SMTP
target is **Mailpit**, a local mail catcher. In production it is **Brevo**
(authenticated SMTP relay). Email is **disabled by default**. While it is
disabled, every existing feature behaves exactly as before.

> Out of scope for this phase: password reset, email verification and
> email-change endpoints, and Google OAuth. Their templates and the protected
> delivery path are ready (§11). The endpoints come in later phases.

---

## 1. Architecture

```
 Web request (register, admin decision, premium approval)
   │  business transaction COMMIT
   ▼
 TransactionalEmailNotifier ── never throws; no-op while disabled
   │  IEmailOutboxService.EnqueueAsync  (validate → INSERT, no SMTP)
   ▼
 dbo.EmailOutbox  (Pending)
   ▲            │ claim (UPDLOCK + READPAST), lease, fencing LockId
   │            ▼
 EmailOutboxWorker (BackgroundService) → EmailOutboxProcessor
   │   render (IEmailTemplateRenderer) → send (IEmailService = SmtpEmailService)
   ▼
 Sent / Pending (retry, backoff) / Failed / Cancelled
```

| Layer | Location | Contents |
|---|---|---|
| Domain | `Yerbul.Domain/Email/` | `EmailOptions`, `EmailOptionsValidation`, `EmailAddressRules`, contracts (`IEmailService`, `IEmailTemplateRenderer`, `IEmailOutboxService`, `IEmailOutboxRepository`, `ISensitivePayloadProtector`), `EmailMessage`, `EmailSendResult`, `EmailOutboxMessage`, `EmailTemplateKind` |
| Infrastructure | `Yerbul.Infrastructure/Email/` | `SmtpEmailService` (MailKit/MimeKit), `EmailOutboxRepository` (Dapper) |
| Application | `Yerbul.Application/Email/` | `EmailTemplateCatalog`, `EmailTemplateRenderer`, `EmailOutboxService`, `EmailRetryPolicy`, `EmailOutboxProcessor`, `EmailOutboxWorker`, `EmailOptionsValidator`, embedded templates under `Email/Templates/` |
| Web | `Yerbul.Web/Services/Email/` | `AddYerbulEmail()` DI registration, `DataProtectionSensitivePayloadProtector`, `TransactionalEmailNotifier` |

The interfaces live in Domain because the existing project graph is
Application → Infrastructure → Domain, and Infrastructure implements them.

### Notifications wired to existing events

| Event (after commit) | Template | Idempotency key |
|---|---|---|
| New account (`POST /api/auth/register`) | `WelcomeEmail` | `welcome:user:{userId}` |
| New business application (registration) | `BusinessRegistrationReceived` | `business-received:business:{id}` |
| Admin approves a business | `BusinessApproved` | `business-decision:{id}:approved` |
| Admin rejects a business (with reason) | `BusinessRejected` | `business-decision:{id}:rejected` |
| Admin approves User Premium | `PremiumActivated` | `premium-activated:request:{id}` |

`BusinessSuspended`, `PremiumExpiring` and `PremiumExpired` are ready as
templates. Business suspension and the expiry scheduler do not exist yet
(Execution Phase 9 / roadmap "Future admin business lifecycle").
Recipients are active accounts only. Language comes from `Users.PreferredLang`.
Registration now stores the UI language (`tr`/`en`/`ar`) and falls back to `tr`.

## 2. NuGet packages

| Package | Version | Project | Why |
|---|---|---|---|
| `MailKit` | 4.18.2 | Yerbul.Infrastructure | SMTP client (brings `MimeKit` 4.18.2) |
| `Microsoft.Extensions.Options` | 8.0.2 | Yerbul.Infrastructure | `IOptionsMonitor<EmailOptions>` |
| `Microsoft.Extensions.Logging.Abstractions` | 8.0.0 | Yerbul.Infrastructure | structured logging |

MailKit 4.18.2 is the latest 4.x release and has been out for more than two
weeks, as the roadmap requires. It targets `net8.0`. The 5.x line is a new
major version that splits the package. Moving to it is a separate,
deliberate upgrade.

## 3. Configuration (`Email` section)

| Key | Default | Notes |
|---|---|---|
| `Enabled` | `false` | Master switch. Delivery runs only when `Enabled=true` **and** `Provider≠Disabled`. |
| `Provider` | `Disabled` | `Disabled`, `Mailpit` (local, loopback host only, not allowed in Production), `Brevo` (credentials + TLS required). |
| `Host` / `Port` | – / `1025` | SMTP endpoint. |
| `Username` / `Password` | empty | **Secrets.** User Secrets locally, environment variables in production. |
| `SenderName` / `SenderAddress` | `YerBulGo` / – | Sender identity. Must be a domain you verified in Brevo. |
| `ReplyToAddress` | empty | Optional. |
| `SupportAddress` | empty | Optional footer contact. Omitted when empty; never invented. |
| `Security` | `None` | `None` (Mailpit only), `StartTls` (port 587), `SslOnConnect` (port 465). |
| `ConnectionTimeoutSeconds` | `15` | Per SMTP operation. One send is capped at 3× this value. |
| `MaxRetryCount` | `5` | Retries after the first attempt (total attempts = value + 1). |
| `RetryDelaySeconds` / `MaxRetryDelaySeconds` | `60` / `3600` | Exponential backoff (§8). |
| `PublicBaseUrl` | – | Base for every link. Must be public **https** in Production. Action links must point under it. |
| `LogoUrl` | empty | Optional public **https** logo. When empty, the logo is embedded (CID inline image). |
| `DefaultLanguage` | `tr` | Fallback language. |
| `Outbox:WorkerEnabled` | `true` | Run the worker in this process. |
| `Outbox:BatchSize` | `10` | Messages claimed per iteration. |
| `Outbox:PollIntervalSeconds` | `10` | Idle polling interval. |
| `Outbox:LeaseSeconds` | `600` | Must be ≥ BatchSize × ConnectionTimeoutSeconds × 3. |
| `Outbox:RetentionDays` | `30` | Finished rows older than this are deleted. |
| `Outbox:CleanupIntervalMinutes` | `60` | How often cleanup runs. |
| `Outbox:MaxSensitiveLifetimeMinutes` | `1440` | Upper bound for authentication message expiry. |

**Startup behaviour:** while email is disabled, nothing is validated and no
worker starts. When it is enabled, options are validated on start
(`ValidateOnStart`) and templates are loaded. Invalid settings stop the host
before Kestrel listens. The error names the setting but never shows its
value. Runner step 6 verifies this.

Placeholders are in `Yerbul.Web/appsettings.example.json`.

### Environment variables (production)

```
Email__Enabled=true
Email__Provider=Brevo
Email__Host=smtp-relay.brevo.com
Email__Port=587
Email__Security=StartTls
Email__Username=<Brevo SMTP login>
Email__Password=<Brevo SMTP key>
Email__SenderName=YerBulGo
Email__SenderAddress=<no-reply address on your verified domain>
Email__ReplyToAddress=<optional>
Email__SupportAddress=<optional, real monitored mailbox>
Email__PublicBaseUrl=https://<your configured public domain>
Email__LogoUrl=<optional https URL>
```

## 4. Local Mailpit setup (Windows PowerShell)

Mailpit runs from `tools/mailpit/compose.yaml` (image `axllent/mailpit:v1.27`).
Both ports are bound to **127.0.0.1**, so the inbox is not reachable from
other machines, and Mailpit never relays mail to the internet.

```powershell
# from the repository root, Docker Desktop running
docker compose -f tools/mailpit/compose.yaml up -d      # start
Start-Process http://localhost:8025                      # open the inbox
docker compose -f tools/mailpit/compose.yaml ps          # status
docker compose -f tools/mailpit/compose.yaml logs -f     # logs
docker compose -f tools/mailpit/compose.yaml down        # stop and remove
```

- SMTP: `127.0.0.1:1025`
- Web UI and REST API: `http://localhost:8025` (API: `/api/v1/messages`, `/api/v1/search?query=to:"x@y.test"`)

### Run the app against Mailpit

Mailpit settings are not secrets. Set them for the current PowerShell
session only:

```powershell
$env:Email__Enabled = 'true'
$env:Email__Provider = 'Mailpit'
$env:Email__Host = '127.0.0.1'
$env:Email__Port = '1025'
$env:Email__Security = 'None'
$env:Email__SenderAddress = 'no-reply@yerbulgo.test'
$env:Email__PublicBaseUrl = 'http://localhost:5000'
dotnet run --project Yerbul.Web
```

Alternatively, copy the `Email` block from `appsettings.example.json` into
your local, gitignored `appsettings.Development.json` and set `"Enabled": true`.
Apply migration 023 to your **development** database first (§9). Otherwise
enqueue fails, gets logged, and the originating action still succeeds.

## 5. Brevo production preparation (manual)

1. Create or verify the sending domain in Brevo. Add the SPF, DKIM and DMARC
   DNS records that Brevo shows for it.
2. Brevo → *SMTP & API* → *SMTP*: create an SMTP key. The login is shown there.
3. Store the login and key **only** as `Email__Username` / `Email__Password`
   in the hosting environment. Never put them in a file, chat or log.
4. Set `Email__SenderAddress` to an address on the verified domain and
   `Email__PublicBaseUrl` to the real public https URL.
5. Deploy migration 023 (§9), then set `Email__Enabled=true`.
6. Send one test notification to a mailbox you own. Check Brevo's
   *Transactional → Logs*. Brevo accepting a message (SMTP 250) does not prove
   it reached the inbox; see §8.

For local testing with real Brevo credentials, use User Secrets only:

```powershell
dotnet user-secrets set "Email:Username" "<login>" --project Yerbul.Web
dotnet user-secrets set "Email:Password" "<smtp key>" --project Yerbul.Web
```

## 6. Templates

12 templates × 3 languages: `WelcomeEmail`, `EmailVerification`,
`PasswordReset`, `PasswordChanged`, `EmailChangeVerification`,
`BusinessRegistrationReceived`, `BusinessApproved`, `BusinessRejected`,
`BusinessSuspended`, `PremiumActivated`, `PremiumExpiring`, `PremiumExpired`.

```
Yerbul.Application/Email/Templates/
  layout.html                 shared responsive HTML layout (tables, inline CSS, no JS)
  layout.txt                  shared plain-text layout
  Localization/tr.json        common strings + per-template subject/preheader/heading/paragraphs/details/button/notices
  Localization/en.json
  Localization/ar.json
  Assets/yerbulgo-logo-email.png   400×84 crop of the existing light wordmark (21 KB)
```

All files are **embedded resources** of `Yerbul.Application.dll`, so every
build and publish carries them. `run-phase3.ps1` verifies this on the publish
output.

- **Parameters** (`EmailTemplateCatalog`): `CustomerName` (optional on all),
  `BusinessName`, `ActionUrl`, `ExpirationMinutes`, `ApplicationDate`,
  `RejectionReason`, `SuspensionReason`, `SubscriptionEndDate`, `ChangedAt`,
  `NewEmail`. Dates are ISO-8601 UTC and are rendered in Turkey time in the
  recipient's language. Missing, unknown or invalid variables throw
  `EmailTemplateException`. The worker marks such a message `Failed`
  (no retry).
- **Encoding**: every value is HTML-encoded and wrapped in `<bdi>`. Turkish
  and Arabic letters stay readable UTF-8. Resource strings are trusted
  content.
- **Design**: off-white `#f5f8fb` background, white 600 px card with
  16 px radius and teal `#08a9c4` top bar. Navy `#06132b` headings, body text
  `#334155`, muted text `#526177`. The button is `#06758f` (5.3:1 contrast on
  white, WCAG AA; the site's `#078bae` is only 3.9:1). Font stack:
  Inter / Segoe UI / Arial (Arabic: Tahoma / Segoe UI / Noto Sans Arabic).
  Under 620 px a media query switches to a full-width card and button. Every
  button has a copy-paste link fallback. The logo has a styled `alt`, so it
  stays readable with images off. There are no tracking pixels. The 3D
  mascot (`yeri.glb`) cannot be used in email and is not included.
- **Logo**: embedded via CID by default, so no localhost URL ever appears in
  an email. Set `Email:LogoUrl` to a public https asset to link it instead.
- **Promises**: the texts only describe features that exist. For example,
  Premium emails do not list benefits, because they are not enforced yet
  (F-PREM-01). Rejection emails do not promise resubmission.

## 7. Localization

`tr` (default), `en`, `ar`. The language comes from `Users.PreferredLang`.
Unknown values fall back to `Email:DefaultLanguage`, and regional variants
are normalized (`ar-SA` → `ar`). Arabic output has `dir="rtl"`,
`text-align:right`, right-aligned button and logo, and links wrapped in
`<span dir="ltr">`. Arabic dates use the Gregorian calendar. The same layout
serves all three languages.

### Previews (development only)

```powershell
dotnet run --project tools/EmailPreview/EmailPreview.csproj      # -> artifacts/email-previews/
node tests/e2e/email-preview-screenshots.mjs                    # -> artifacts/email-previews/screenshots/
Start-Process artifacts/email-previews/index.html
```

The tool uses synthetic data only. It refuses to write inside `wwwroot`,
never sends email, and is not part of the published app. `artifacts/` is
gitignored. There is no HTTP preview or test-send endpoint.

## 8. Outbox lifecycle and retry policy

```
Pending ──claim──▶ Processing ──250 accepted──▶ Sent
   ▲                  │──transient error, attempts left──▶ Pending (NextAttemptAtUtc = now + backoff)
   │                  │──transient error, last attempt──▶ Failed
   │                  │──permanent 5xx / invalid recipient / template error──▶ Failed
   │                  │──expired / protected payload unreadable──▶ Cancelled
   └──released (shutdown before send, provider disabled; attempt refunded)
```

- **Claiming**: one `UPDATE … OUTPUT` over `TOP(n)` with
  `UPDLOCK, READPAST, ROWLOCK`. Concurrent workers never get the same row
  (tested with 4 parallel claimers).
- **Lease and fencing**: a claim sets `LockId` and `LockedUntilUtc`. Every
  later update requires the same `LockId`, so a worker that lost its lease
  cannot overwrite newer state.
- **Recovery**: a `Processing` row whose lease expired is claimed again
  (worker crash or restart). If it already used its final attempt, it is
  marked `Failed` ("outcome unknown").
- **Shutdown**: messages not yet started are released without using an
  attempt. A message interrupted mid-SMTP stays `Processing` until its lease
  expires, because SMTP may already have accepted it.
- **Backoff**: `RetryDelaySeconds × 2^(attempt−1)`, capped at
  `MaxRetryDelaySeconds`. Defaults: 60 s, 120 s, 240 s, 480 s, 960 s
  (5 retries).
- **Duplicates**: an optional `IdempotencyKey` has a filtered unique index.
  A duplicate enqueue returns `Duplicate` and the existing id.
- **Delivery semantics: at-least-once, never exactly-once.** A crash between
  SMTP acceptance and `MarkSent` causes a resend. The `Message-ID` header is
  stable per outbox id (`<id>@sender-domain`), so receivers can de-duplicate.
  `Sent` means **the SMTP server accepted the message**. It does not confirm
  inbox delivery. Bounces, spam placement and opens are visible only in
  Brevo's logs and webhooks (future work).
- **Expiry**: `ExpiresAtUtc` messages are cancelled, not delivered late.
- **Retention**: `Sent`/`Failed`/`Cancelled` rows older than `RetentionDays`
  are deleted in batches of 500.
- **Errors** stored in `LastError` are sanitized: SMTP status and error
  code, exception type, never credentials or bodies. Logs mask recipients
  (`ay***@domain`) and never contain passwords, links or bodies.
- **Web requests** only INSERT. They never wait for SMTP. SMTP failures never
  touch business transactions, because enqueue happens after the commit and
  the notifier swallows every error.

## 9. Migration deployment (`database/023_create_email_outbox.sql`)

- Creates **only** `dbo.EmailOutbox` and its indexes and constraints. It is
  idempotent (`IF OBJECT_ID … IS NULL`) and backward compatible: no existing
  table, column or row changes.
- In this phase it was applied **only** to isolated `YerbulDB_IntegrationTest_*`
  databases. It was **not** applied to `YerbulDB`.
- The current application stays compatible with a database **without**
  the table while email is disabled: no code path touches the table then.
- Deliberate deployment:
  1. Back up the database.
  2. `sqlcmd -S <server> -d <database> -E -C -I -b -i database/023_create_email_outbox.sql`
  3. Check: `SELECT OBJECT_ID('dbo.EmailOutbox')` is not NULL.
  4. Only then set `Email__Enabled=true`.
- Rollback: set `Email__Enabled=false`. The table can stay. If it really must
  go, run `DROP TABLE dbo.EmailOutbox` after disabling email.

## 10. Tests

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests/e2e/run-phase3.ps1
#   -SkipRealOllama                  skip the real-AI baseline test
#   -SkipBaseline -DatabaseName X    reuse an isolated DB that already has the baseline fixture
```

The runner starts Mailpit if needed and runs the full 124-test baseline on a
new isolated database. It re-applies migration 023, then runs
`tests/EmailInfrastructureChecks` (template, localization, encoding,
configuration, retry, outbox SQL, concurrency, recovery and Mailpit delivery
checks). It generates previews and screenshots, publishes Release, verifies
the embedded resources, and checks that invalid configuration stops startup.
Finally it starts the published app with email → Mailpit and runs
`tests/e2e/scenarios/phase3-email.spec.mjs`, which covers registration,
admin approve/reject, premium approval and outbox state.

Standalone:

```powershell
$env:EMAIL_TEST_CONNECTION = 'Server=localhost;Database=YerbulDB_IntegrationTest_<name>;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True'
dotnet run --project tests/EmailInfrastructureChecks -c Release -- --require-db --require-mailpit
```

## 11. Future authentication integration points

Password reset, email verification and email change must:

1. Create a random token (≥ 32 bytes), store only its SHA-256 hash and
   expiry in their own table (roadmap §3.1/§3.2), and build the URL under
   `Email:PublicBaseUrl`.
2. Enqueue with the URL in **`SensitiveParameters`** (never `Parameters`) and
   with `ExpiresAtUtc` equal to the token expiry (≤ `MaxSensitiveLifetimeMinutes`):

   ```csharp
   await outbox.EnqueueAsync(new EmailEnqueueRequest {
       Template = EmailTemplateKind.PasswordReset, RecipientAddress = user.Email, UserId = user.Id,
       Language = user.PreferredLang, ExpiresAtUtc = expiresAtUtc,
       Parameters = new Dictionary<string, string?> { ["CustomerName"] = name, ["ExpirationMinutes"] = "60" },
       SensitiveParameters = new Dictionary<string, string?> { ["ActionUrl"] = resetUrl }
   }, ct);
   ```

   `EmailOutboxService` rejects a sensitive variable in plain parameters, a
   missing expiry and an expiry beyond the maximum.
3. Use the `auth-sensitive` rate-limit policy that already exists.

**Protected delivery:** sensitive parameters are encrypted with ASP.NET Core
Data Protection, using the purpose `Yerbul.Email.Outbox.SensitivePayload.v1`
and a time-limited protector whose expiry equals `ExpiresAtUtc`. The database
never sees the token or the URL. After expiry, after tampering, or if the key
ring is lost, decryption fails and the worker marks the message `Cancelled`
instead of sending a stale link. The user can simply request a new one.

**Key management requirements:**

- Keys are persisted in `App_Data/Keys` (existing configuration, gitignored).
- Production needs **one shared, persistent key ring** for all instances
  (file share, Azure Blob + Key Vault, or Redis). Protect the keys at rest
  (`ProtectKeysWithCertificate` / DPAPI / Key Vault).
- The default 90-day key rotation is fine. Old keys stay in the ring for
  decryption.
- Losing the ring only cancels pending authentication emails. It never
  exposes them.
- The emailed token is the secret. Keep token lifetimes short (password
  reset 60 min, verification ≤ 24 h).

## 12. Troubleshooting

| Symptom | Cause / fix |
|---|---|
| Startup fails with `Email:…` validation errors | Email is enabled with incomplete settings. Fix the named key, or set `Email__Enabled=false`. |
| Log: `dbo.EmailOutbox does not exist` | Migration 023 is not applied to that database (§9). The originating action still succeeded. |
| Messages stay `Pending` with `SMTP connection failed` | Mailpit or Brevo is unreachable. Run `docker compose -f tools/mailpit/compose.yaml ps`. Check host, port and firewall. |
| `SMTP authentication failed` | Wrong Brevo login or SMTP key. Rotate the key in Brevo and update the environment variable. |
| `TLS handshake … failed` | `Security` does not match the port (587 → `StartTls`, 465 → `SslOnConnect`). |
| `Cancelled` with "Protected payload expired or unreadable" | The link expired before delivery, or the Data Protection key ring changed. Expected; the user requests a new link. |
| `Failed` with "Template rendering failed" | A caller passed missing or invalid variables. See the message for the variable name. |
| Nothing arrives in Mailpit | Check that `Email__Enabled=true`, `Email__Provider=Mailpit` and the outbox row exist (`SELECT Status, LastError FROM dbo.EmailOutbox`). |
| Inspect the queue | `SELECT TOP 50 Status, TemplateKey, Language, AttemptCount, NextAttemptAtUtc, LastError FROM dbo.EmailOutbox ORDER BY Sequence DESC` |

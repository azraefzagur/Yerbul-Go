# Secure Configuration (Phase 0.1 — F-SEC-01)

How YerBulGo loads secrets, and what to do when they rotate. This supersedes
any informal guidance in `README.md`. Scope: **Phase 0.1 only** —
authentication/email/OAuth features documented in
[`COMPLETION_ROADMAP.md`](./COMPLETION_ROADMAP.md) land in later phases.

> **Never** paste a real secret into a tracked file, commit message, pull
> request, issue, chat, or terminal recording. If you suspect a secret has
> leaked, treat it as compromised and rotate it immediately.

---

## 1. Where secrets live

| Secret / setting                | Development source           | Production source                         |
|---------------------------------|------------------------------|-------------------------------------------|
| `JwtSettings:Secret`            | ASP.NET Core User Secrets    | Environment variable `JwtSettings__Secret` |
| `GeminiSettings:ApiKey`         | User Secrets (only if used)  | Environment variable `GeminiSettings__ApiKey` (only when `AI:Provider=Gemini`) |
| `ConnectionStrings:DefaultConnection` | `appsettings.json` (local, gitignored) using Windows Integrated Auth | Environment variable `ConnectionStrings__DefaultConnection` or Azure App Config |
| `Ollama:Endpoint`               | `appsettings.Development.json` | Environment variable `Ollama__Endpoint` |
| `Email:Username` / `Email:Password` (Brevo SMTP login / key) | User Secrets (only when testing Brevo locally; Mailpit needs none) | Environment variables `Email__Username` / `Email__Password` |
| Other `Email:*` settings (non-secret) | Session env vars or local `appsettings.Development.json` | `Email__*` environment variables — see [`EMAIL_INFRASTRUCTURE.md`](./EMAIL_INFRASTRUCTURE.md) |

Tracked configuration files only carry **structure** and **placeholders**:

- `Yerbul.Web/appsettings.example.json` — safe template with
  `REPLACE_WITH_...` placeholders. Copy to `appsettings.json` locally if
  you prefer a per-machine fallback (it is gitignored).
- `Yerbul.Web/appsettings.json` — kept on disk with **empty strings** for
  all secret keys; it is **gitignored** (`.gitignore:66`), so local edits
  stay local.
- `Yerbul.Web/appsettings.Development.json` — only non-sensitive developer
  defaults (AI provider, Ollama endpoint). Also gitignored
  (`.gitignore:67`).

The ASP.NET configuration precedence (last wins) is:
`appsettings.json` → `appsettings.{Environment}.json` → **User Secrets**
(Development only) → environment variables → command-line arguments.

---

## 2. First-time local development setup

Prerequisites: .NET 8 SDK, SQL Server reachable from your workstation,
Ollama running locally (optional but recommended).

1. Clone the repository and `cd` into it.
2. Initialize User Secrets for `Yerbul.Web` (the `UserSecretsId` is already
   recorded in `Yerbul.Web/Yerbul.Web.csproj`, so this is idempotent):
   ```powershell
   dotnet user-secrets init --project Yerbul.Web
   ```
3. Generate a strong JWT signing key and store it **directly in User
   Secrets**. The following PowerShell one-liner avoids ever displaying
   the value:
   ```powershell
   $bytes = New-Object byte[] 48
   [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
   $null = dotnet user-secrets set "JwtSettings:Secret" ([Convert]::ToBase64String($bytes)) --project Yerbul.Web
   Remove-Variable bytes
   ```
   On bash/zsh:
   ```bash
   dotnet user-secrets set "JwtSettings:Secret" "$(openssl rand -base64 48)" --project Yerbul.Web >/dev/null
   ```
4. **Only if you plan to use Gemini** as the active AI provider: generate
   an API key in your own Google AI Studio account and store it the same
   way:
   ```powershell
   dotnet user-secrets set "GeminiSettings:ApiKey" "<your-new-gemini-key>" --project Yerbul.Web
   ```
   If you leave `AI:Provider = "Ollama"` (the default), no Gemini key is
   required and startup will not ask for one.
5. Run the app:
   ```powershell
   dotnet run --project Yerbul.Web
   ```

### Required configuration keys (dev)

| Key                        | Required when                                  |
|----------------------------|------------------------------------------------|
| `JwtSettings:Secret`       | Always.                                        |
| `JwtSettings:Issuer`       | Always. Default `YerBulGo` already in file.    |
| `JwtSettings:Audience`     | Always. Default `YerBulGoUsers` already in file.|
| `JwtSettings:ExpiryMinutes`| Always. Default `60`.                          |
| `GeminiSettings:ApiKey`    | Only when `AI:Provider = "Gemini"`.            |
| `ConnectionStrings:DefaultConnection` | Always.                             |

### Verifying the setup

```powershell
dotnet user-secrets list --project Yerbul.Web
# Should print exactly one line per expected key. Values are not printed
# by the shell when you redirect them, but `list` will show them — treat
# the terminal as sensitive output.
```

Expected console on first successful `dotnet run`:

```
Now listening on: http://localhost:5000
Application started. Press Ctrl+C to shut down.
```

---

## 3. Production deployment

Production **never** reads User Secrets. Every secret must be supplied as
a process environment variable (ASP.NET Core maps `__` to the config
delimiter `:`):

| Environment variable                 | Maps to                              |
|--------------------------------------|---------------------------------------|
| `JwtSettings__Secret`                | `JwtSettings:Secret`                  |
| `JwtSettings__Issuer`                | `JwtSettings:Issuer` (optional override) |
| `JwtSettings__Audience`              | `JwtSettings:Audience` (optional override) |
| `JwtSettings__ExpiryMinutes`         | `JwtSettings:ExpiryMinutes` (optional override) |
| `GeminiSettings__ApiKey`             | Only when `AI:Provider=Gemini`        |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string        |
| `AI__Provider`                       | `Ollama` or `Gemini`                  |
| `Ollama__Endpoint`                   | Base URL for Ollama when used         |
| `ASPNETCORE_ENVIRONMENT`             | `Production`                          |
| `Email__Username` / `Email__Password` | Brevo SMTP login / key (only when `Email__Provider=Brevo`) |
| `Email__Enabled`, `Email__Provider`, `Email__Host`, … | Non-secret email settings — see `EMAIL_INFRASTRUCTURE.md` §3 |

Recommended stores:

- **Azure App Service** → Configuration → Application Settings
  (the portal maps these into env vars automatically).
- **Docker / Kubernetes** → secret-managed env vars; never `COPY` a
  real `appsettings.*.json` into the image.
- **IIS / Windows service** → `setx /M` or the service's "Environment"
  section; restart required.

The app validates at startup (`Yerbul.Web/Program.cs`):

- `JwtSettings:Secret` must exist **and** be at least 32 bytes
  (UTF-8). A shorter value is a programming error.
- When `AI:Provider = "Gemini"` is selected, `GeminiSettings:ApiKey`
  must also be present.

If either check fails the host throws `InvalidOperationException` before
the Kestrel socket opens, preventing a half-configured production boot.

---

## 4. Startup behaviour by configuration state

| State                                               | Development             | Production              |
|-----------------------------------------------------|-------------------------|-------------------------|
| JWT secret missing                                  | Startup fails           | Startup fails           |
| JWT secret present, ≥ 32 bytes                      | Starts                  | Starts                  |
| `AI:Provider=Ollama`, no Gemini key                 | Starts                  | Starts                  |
| `AI:Provider=Gemini`, no Gemini key                 | Startup fails           | Startup fails           |
| `AI:Provider=Gemini`, key present                   | Starts                  | Starts                  |
| `Email:Enabled=false` (default)                     | Starts, no email        | Starts, no email        |
| `Email:Enabled=true`, invalid/incomplete `Email:*`  | Startup fails           | Startup fails           |
| `Email:Provider=Mailpit`                            | Starts (loopback only)  | Startup fails           |

The app **never** silently generates a new JWT secret on startup. That
would invalidate every live session on every deploy and quietly disable
anti-forgery for legitimate users.

---

## 5. JWT rotation procedure

Rotating the JWT signing key invalidates every currently issued token.
Every active user cookie will be rejected on the next request and users
will have to sign in again. Plan the rotation for a low-traffic window.

### Development

```powershell
$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$null = dotnet user-secrets set "JwtSettings:Secret" ([Convert]::ToBase64String($bytes)) --project Yerbul.Web
Remove-Variable bytes
dotnet user-secrets list --project Yerbul.Web  # confirm the key still appears
```

Restart `dotnet run`. Clear the `X-Access-Token` cookie in your browser or
sign out + sign in.

### Production

1. Generate a new ≥ 32-byte random value in your secret store.
2. Update `JwtSettings__Secret` in the target environment.
3. Restart the application process (rolling if you have multiple
   instances).
4. All users must sign in again. Expect a short spike in
   `401 Unauthorized` responses from endpoints decorated with
   `[Authorize]` as old cookies are rejected.

### Why there is no "support the old key for one grace period" option

JWT HS256 does not support multi-key verification without additional
machinery. Phase 0.1 deliberately keeps the surface small; if you need
seamless rotation later, switch the handler to accept a list of keys
sourced from config (see Phase 3.3 for the related `SecurityStamp`
work).

---

## 6. Gemini API key replacement procedure

> This project currently defaults to `AI:Provider = "Ollama"` and the
> Yeri AI tests pass without any Gemini key. You only need to perform
> these steps if someone switches the provider to Gemini.

### What the assistant did and did not do in Phase 0.1

- The agent **removed** the previously committed Gemini API key value
  from the local `Yerbul.Web/appsettings.json` (now an empty string) and
  stopped the application from requiring a Gemini key under Ollama.
- The agent **did not** revoke or rotate the key in Google AI Studio —
  that is an external action only the project owner can take.

### MANUAL ACTION REQUIRED

1. Sign in to Google AI Studio (https://aistudio.google.com/).
2. Open **Get API key → API keys** for the project that issued the
   previously committed key.
3. **Delete / revoke** the old key value. Until you do this, the leaked
   key remains valid for anyone who still has access to the historical
   working tree.
4. Click **Create API key** to generate a new one. Do **not** paste it
   into the terminal, `README`, chat, or any tracked file.
5. For local development, store it in User Secrets:
   ```powershell
   dotnet user-secrets set "GeminiSettings:ApiKey" "<paste-key-here>" --project Yerbul.Web
   ```
   For production, set `GeminiSettings__ApiKey` in your deployment
   environment.
6. Only after the new key is live, flip `AI:Provider` to `Gemini` if you
   intend to make the switch. Startup will fail with a clear message if
   the key is still missing.

### Ollama-only operation

Ollama is the default provider. In this mode:

- No Gemini key is needed.
- `IAIClient` resolves to `OllamaAIClient` (see `Program.cs` around the
  `AI:Provider` conditional).
- Startup validation **does not** check `GeminiSettings:ApiKey`.
- `tests/YeriConversationChecks` covers the Ollama intent/chat pipeline
  and the warmup service.

---

## 7. Database credentials

- Default dev connection uses Windows Integrated Authentication
  (`Trusted_Connection=True`); there is no password to externalise.
- Production should use `ConnectionStrings__DefaultConnection` as an
  environment variable pointing at your SQL Server with a credentialed
  account.
- **Never** check in a connection string that contains a real username
  or password. Use `User Id=` / `Password=` only through environment
  variables or a managed identity.
- This phase does not modify the schema or any row.

---

## 8. `.gitignore` reminders

The following patterns are already ignored (see `.gitignore`):

- `**/appsettings*.json` (so your local `appsettings.json` and
  `appsettings.Development.json` cannot be accidentally committed).
- `**/appsettings*.local.json`.
- `**/secrets.json`, `**/secrets.*.json`.
- `.env`, `.env.*` (keep `.env.example` for a template).
- `*.pfx`, `*.p12`, `*.snk`, `*.pem`, `*.key`.
- `**/App_Data/Keys/` (ASP.NET DataProtection keyring).

**Allow-listed** so they stay tracked:

- `**/appsettings.example.json` — the placeholder template.
- `.env.example` — placeholder env template (create if needed).

If you add a new secret store (e.g. `keys/*.json`), extend `.gitignore`
in the same commit as the code that reads it.

---

## 9. Troubleshooting

### "JwtSettings:Secret is not configured or is shorter than 32 bytes."

- Development: run
  `dotnet user-secrets list --project Yerbul.Web`. If the key is missing,
  re-run the generator in §2 step 3.
- Production: confirm `JwtSettings__Secret` is set in the deployment
  environment and that the value is ≥ 32 bytes. The value is base64, so
  24+ characters of base64 are already ≥ 18 bytes — use **48 raw bytes
  base64-encoded** to stay comfortably above the threshold.

### "AI:Provider is set to Gemini but GeminiSettings:ApiKey is not configured."

- Either set `GeminiSettings__ApiKey`, or flip `AI:Provider` back to
  `Ollama`. See §6.

### "`appsettings.json` reappears as modified in `git status`"

- It should not. `**/appsettings*.json` is gitignored. If you see it
  tracked, run `git check-ignore -v Yerbul.Web/appsettings.json` and
  check that someone did not add a negation rule. If it was committed in
  the past, remove it with `git rm --cached Yerbul.Web/appsettings.json`
  and commit — your local copy will stay on disk.

### User Secrets store location

User Secrets are stored outside the repository, under the current OS
user's profile:

- Windows: `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`
- Linux/macOS: `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`

The `UserSecretsId` for this project is in
`Yerbul.Web/Yerbul.Web.csproj`.

### Rotating the key invalidates my own session

Yes — this is expected. Sign in again. If you were relying on an
unexpired JWT in a CLI script, re-issue it against the new key.

---

## 10. Checklist before opening a PR

- [ ] `git status` shows no `appsettings*.json` as modified or untracked.
- [ ] `git diff` on any configuration file I touched shows only empty
      secret values or placeholder strings.
- [ ] `git grep -nE 'ApiKey|Secret' -- '*.json'` only hits the example
      template or empty strings.
- [ ] `dotnet build Yerbul.Web/Yerbul.Web.csproj -c Release` succeeds.
- [ ] `tests/YeriConversationChecks`, `tests/CampaignPublicationChecks`,
      `tests/GlobalExceptionMiddlewareChecks` all print their final
      success line.
- [ ] If I introduced a new secret, I added it to §1, §2, §3, and the
      `.gitignore` section above.

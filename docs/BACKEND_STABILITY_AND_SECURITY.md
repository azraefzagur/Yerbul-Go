# Backend Stability & Security — Phase 0.3 + Phase 1

Companion to [`PROJECT_AUDIT.md`](./PROJECT_AUDIT.md),
[`COMPLETION_ROADMAP.md`](./COMPLETION_ROADMAP.md),
[`SECURE_CONFIGURATION.md`](./SECURE_CONFIGURATION.md) and
[`REPOSITORY_CLEANUP.md`](./REPOSITORY_CLEANUP.md).

Phase scope: F-AUTH-01 (unverified email change), F-RATE-01 (no auth rate
limit), F-CONFIG-01 (SPA fallback masking API 404s), F-LOG-01
(`Console.WriteLine` debug logs), and a focused review of the authentication
flow and the orphan controller/admin stubs.

- Date: 2026-12-14
- Branch: `fix/yeri-location-and-warmup`
- Baseline it was built against: Phase 0.1 + Phase 0.2 final state
- Nothing was committed, pushed, branch-switched, or applied to the DB.

---

## 1. Issues addressed

| Finding ID   | Area                              | Status     |
|--------------|-----------------------------------|------------|
| F-AUTH-01    | Email change without verification | COMPLETED  (verified change, migration 025) |
| F-RATE-01    | No auth rate limiting             | COMPLETED  |
| F-CONFIG-01  | SPA fallback masking API 404s     | COMPLETED  |
| F-LOG-01     | `Console.WriteLine` JWT logs      | COMPLETED  |
| F-CTRL-01    | Orphan `BusinessController.cs`    | PARTIAL (documented, left in place)  |
| F-ADMIN-01   | Popup ads / reviews stubs         | PARTIAL (preserved; frontend does not navigate to them) |
| F-SESSION-01 | Disabled-account invalidation on every request | DEFERRED to Phase 3.3 (SecurityStamp) |

---

## 2. Root causes

### F-AUTH-01 — email change without verification

`AuthController.UpdateMyEmail` previously overwrote `Users.Email`
immediately on a successful BCrypt-authenticated request. Combined with a
stolen cookie / open session, this was a trivial account-hijack vector.
No email channel exists today to run a verification round-trip, so the
right short-term posture is to refuse the operation and surface a
localized explanation.

**Update (roadmap §3.2):** the block is replaced by a verified change. The
endpoint now requires the current password and only emails a link to the
new address; `Users.Email` changes when that link is used, which also
rotates the security stamp and warns the previous address. See README,
"E-posta doğrulama ve e-posta değişikliği".

### F-RATE-01 — no auth rate limiting

`Program.cs` never called `AddRateLimiter`/`UseRateLimiter`. Login,
register, and password change were trivially brute-forceable.

### F-CONFIG-01 — API 404 masked by SPA fallback

`app.MapFallbackToFile("index.html")` is a catch-all that competes only
against mapped endpoints. Because no controller handled e.g.
`/api/does-not-exist`, the fallback returned `200 text/html` carrying
`index.html`. The audit documented this as a routing bug; Phase 0.2 then
reproduced it against a live boot.

### F-LOG-01 — `Console.WriteLine` on every JWT failure

`Program.cs:152` and `:157` wrote raw `Console.WriteLine` lines inside
`JwtBearerEvents.OnAuthenticationFailed` / `OnChallenge`. Noise in dev,
unstructured in prod, and bypasses any log level / sink the operator
configures.

### 400 reported during Phase 0.2 verification

Not a code bug. `appsettings.json` ships `"AllowedHosts": "localhost"`.
The Phase 0.2 probe hit `http://127.0.0.1:...` and got a `400` from
`HostFilteringMiddleware` because the Host header did not match. A
normal browser navigating to `http://localhost:…` is unaffected — now
verified end-to-end (§9). No middleware change is required.

---

## 3. Implementation decisions

- **Temporary block, not a schema change**: `UpdateMyEmail` is the only
  surface that mutates `Users.Email`; closing it refuses every path. No
  table / column changes. When Phase 2 (`IEmailService`) + Phase 3.2
  (email verification tokens) land, the endpoint will accept the
  request but issue a verification round-trip instead of mutating
  directly. Frontend input stays `readonly` to avoid misleading users.
- **Rate limiting via built-in `Microsoft.AspNetCore.RateLimiting`**:
  fixed-window partitions, 60-second window. Policies are named so
  future endpoints (password reset, email verification) can attach them
  with a one-line `[EnableRateLimiting]`.
- **Trust model for client identity**: the server **does not** trust
  `X-Forwarded-For`. Anonymous rate-limit partitions key on
  `HttpContext.Connection.RemoteIpAddress`. If a reverse proxy is in
  front of this app, operators must enable `UseForwardedHeaders` with
  a `KnownProxies` allow-list; this change does not add the wrong kind
  of trust to a value an attacker controls.
- **Per-user key for authenticated endpoints**: password change keys on
  the user id claim so a shared NAT does not punish unrelated users.
- **API 404 via `MapFallback("/api/{**rest}", …)`**: template-based
  fallback creates an endpoint with the lowest route priority. Real
  controller routes still win; only truly unmatched `/api/*` requests
  reach it. The initial attempt (`MapWhen`) was rejected because it
  branches the pipeline and shadows controllers (a regression the new
  test suite would have caught).
- **`ILogger` scoped per event**: the JWT events resolve
  `ILoggerFactory` from the `HttpContext.RequestServices` so logs honor
  the app's log level config. Debug level, path + exception type only,
  no token value, no body, no header dump, no personal info.
- **Frontend keeps the same visual language**: the profile card still
  shows the email, with an inline `<p role="status">` explanation and a
  disabled button. No redesign; no toast says "updated" when nothing
  changed.
- **Localization follows the existing JSON-per-locale pattern**: new
  `auth.emailChangeDisabled.*` and `auth.errors.*` groups mirror the
  existing structure in `wwwroot/i18n/{tr,en,ar}.json`.
- **Orphan `BusinessController.cs` kept**: it is **unused** by the
  frontend (all fetches target `BusinessesController` plural), and
  returning less data than the authoritative controller. Task
  restriction forbids deletion; it is flagged in §7 for a follow-up PR.

---

## 4. Changed and created files

### Backend

- `Yerbul.Web/Program.cs`
  - Added `using Microsoft.AspNetCore.RateLimiting`,
    `System.Threading.RateLimiting`, `System.Security.Claims`,
    `System.Text.Json`.
  - Added the `AddRateLimiter` block with `auth-login`, `auth-register`,
    `auth-password`, and `auth-sensitive` policies, `OnRejected` writes
    the shared `{code:"RATE_LIMITED",message:...}` body, sets
    `Retry-After`.
  - Replaced two `Console.WriteLine` calls in `JwtBearerEvents` with
    `ILoggerFactory`-created loggers (`"Yerbul.Auth.Jwt"`, `Debug` level).
  - Added `app.UseRateLimiter()` after `UseAuthentication`/`UseAuthorization`.
  - Added `MapFallback("/api/{**_apiRest}", …)` before
    `MapFallbackToFile("index.html")` so unknown `/api/*` paths return
    a JSON `404` with code `API_ENDPOINT_NOT_FOUND`.
- `Yerbul.Web/Controllers/AuthController.cs`
  - Added `using Microsoft.AspNetCore.RateLimiting`.
  - `[EnableRateLimiting("auth-register")]` on `Register`.
  - `[EnableRateLimiting("auth-login")]` on `Login`.
  - `[EnableRateLimiting("auth-password")]` on `UpdateMyPassword`.
  - `UpdateMyEmail` rewritten to return `403` with
    `{code:"EMAIL_VERIFICATION_REQUIRED", message:"E-posta adresi değişikliği, doğrulama sistemi tamamlanana kadar geçici olarak kullanılamıyor."}`.
    `[Authorize]` still required so anonymous callers get `401`.
- `Yerbul.Web/appsettings.json`
  - Added the `AuthRateLimiting` section with the dev defaults.
- `Yerbul.Web/appsettings.example.json`
  - Same addition so operators see the keys when seeding a new env.

### Frontend

- `Yerbul.Web/wwwroot/js/app.js`
  - Added `window.getApiErrorMessage(response)` and
    `window.safeApiCall(url, options, isJson)` helpers that localize
    401/403/404/429/5xx/network/unexpected states via
    `yerbulI18n.t('auth.errors.*')`, never claim success on a non-2xx
    response, and never crash on non-JSON bodies.
  - `renderProfile` email input is now `readonly` with an inline
    localized explanation; the "Değiştir" button is disabled and
    labeled "E-posta değişikliği şu anda kullanılamıyor".
  - `window.saveProfileEmail` and `bpEditEmail` are safe no-ops that
    show the localized disabled message instead of posting.
  - The combined profile `saveAll` path surfaces the localized disabled
    message if the user edits the email field; it never mutates
    `profileCache.profileData.email`.
  - Business dashboard account card email input + button are disabled
    with the same explanation.
- `Yerbul.Web/wwwroot/i18n/tr.json`, `en.json`, `ar.json`
  - New `auth.emailChangeDisabled.{label,message,buttonDisabled}`.
  - New `auth.errors.{rateLimited,unauthorized,forbidden,notFound,serverError,network,unexpected}`.

### Tests

- `tests/BackendStabilityChecks/BackendStabilityChecks.csproj` — new,
  references `Microsoft.AspNetCore.Mvc.Testing` 8.0 and the web project.
- `tests/BackendStabilityChecks/Program.cs` — new 16-assertion suite
  (see §9).

### Repository root

- `YerBulGo.sln` — new, minimal 4-project solution file. Required by
  `Microsoft.AspNetCore.Mvc.Testing`'s `UseSolutionRelativeContentRoot`
  to find the Web content root during tests. No IDE project references
  were changed.

---

## 5. Rate-limiting configuration

### Policies (all fixed-window, 60s)

| Policy name         | Default limit             | Partition key | Attached endpoint                 |
|---------------------|---------------------------|---------------|-----------------------------------|
| `auth-login`        | 10 / min / IP             | Remote IP     | `POST /api/auth/login`            |
| `auth-register`     | 5  / min / IP             | Remote IP     | `POST /api/auth/register`         |
| `auth-password`     | 5  / min / user           | User id claim | `PUT  /api/auth/me/password`      |
| `auth-sensitive`    | 10 / min / IP             | Remote IP     | *(reserved for Phase 3 password reset / email verification)* |

### Config keys (section `AuthRateLimiting`)

```
AuthRateLimiting:LoginPerMinutePerIp            = 10
AuthRateLimiting:RegisterPerMinutePerIp         = 5
AuthRateLimiting:PasswordChangePerMinutePerUser = 5
AuthRateLimiting:QueueLimit                     = 0
```

Override at runtime with environment variables, e.g.
`AuthRateLimiting__LoginPerMinutePerIp=20`.

### Response shape on rejection

```
HTTP/1.1 429 Too Many Requests
Content-Type: application/json; charset=utf-8
Retry-After: <seconds, when available>

{"code":"RATE_LIMITED","message":"Çok fazla istek gönderildi. Lütfen biraz sonra tekrar deneyin."}
```

### Non-goals

- No permanent account lockout. Rate limits are per time window and
  self-heal.
- Policies do not apply to unrelated endpoints; a 10-client burst to
  `/api/yeri/status` or `/api/businesses` is unaffected (tested — see
  §9 assertion "Non-auth endpoints are not affected by auth-register
  rate limit").

---

## 6. Temporary email-change restriction

### Backend contract

- `PUT /api/auth/me/email`
  - Requires `[Authorize]`. Anonymous callers get `401 Unauthorized`.
  - Authenticated callers get:
    ```
    HTTP/1.1 403 Forbidden
    Content-Type: application/json; charset=utf-8

    {
      "code": "EMAIL_VERIFICATION_REQUIRED",
      "message": "E-posta adresi değişikliği, doğrulama sistemi tamamlanana kadar geçici olarak kullanılamıyor."
    }
    ```
  - **Never** mutates `Users.Email`, `Users.EmailConfirmed`, or
    `Users.UpdatedAt`. The handler does not open a DB connection.
- `PUT /api/auth/me/profile` has always excluded `Email` from its
  payload shape (`UpdateProfileRequest`) and only writes to `Profiles.*`
  columns. Verified by reading the controller top to bottom; no
  parallel mutation path exists.

### Frontend contract

- Customer profile page — email input is `readonly`, button disabled,
  localized explanation inline, no modal.
- Business dashboard — same pattern, both the input and the "Değiştir"
  button are disabled, localized explanation inline.
- Supported locales: Turkish (default), English, Arabic. String keys
  live under `auth.emailChangeDisabled` in all three JSON catalogs.

### Replacement in a later phase

When Phase 2 (`IEmailService`) and Phase 3.2 (email-verification token
store) ship, `UpdateMyEmail` will:
1. Keep `[EnableRateLimiting("auth-sensitive")]`.
2. Issue a `EmailVerifications(Kind='change', NewEmail=…)` row with a
   short-lived hashed token.
3. Send a confirmation email to the **new** address; the mail body
   names both the current and the target address.
4. Only apply the change when the link is clicked within the token's
   expiry window.
5. Bump `SecurityStamp` (Phase 3.3) so any existing JWT cookie for the
   user is invalidated.

The temporary 403 block disappears when that endpoint is replaced.

---

## 7. API routing behaviour

### Before this phase

| Request                                         | Response               |
|-------------------------------------------------|------------------------|
| `GET /api/yeri/status`                          | `200` (controller)     |
| `GET /api/does-not-exist`                       | `200 text/html` (!)    |
| `GET /some-spa-route`                           | `200 text/html`        |

### After this phase (live-verified in §9)

| Request                                         | Response               |
|-------------------------------------------------|------------------------|
| `GET /api/yeri/status`                          | `200` (controller)     |
| `GET /api/does-not-exist`                       | `404 application/json {"code":"API_ENDPOINT_NOT_FOUND",…}` |
| `GET /some-spa-route`                           | `200 text/html` (index.html) |
| `PUT /api/auth/me/email` (anonymous)            | `401`                  |
| `PUT /api/auth/me/email` (authorized)           | `403 EMAIL_VERIFICATION_REQUIRED` |
| `POST /api/auth/register` × 6/min               | 2 OK + 4 `429 RATE_LIMITED` |
| `GET /api/admin/...`                            | Unchanged — admin controllers still routed through MVC conventions. |

The `MapFallback("/api/{**_apiRest}", ...)` endpoint is registered
**after** `MapControllerRoute` so real controller routes always beat it.
It is registered **before** `MapFallbackToFile("index.html")` so the
SPA catch-all never matches an `/api/*` request.

### Admin UI impact

Admin routes under `/admin` are MVC controllers, not `/api/*` endpoints,
so they continue to serve HTML. Their `[Authorize(Policy="ActiveAdmin")]`
and anti-forgery tokens remain unchanged.

---

## 8. Authentication behaviour review

Traced in the existing code:

| Flow                       | Behaviour                                                                                                | Status |
|----------------------------|----------------------------------------------------------------------------------------------------------|--------|
| Register                   | BCrypt hash, serializable transaction, cookie + JWT issued.                                              | PASS   |
| Login (customer / business)| `Users.IsActive = false` → `401` even on correct password. Cookie set with `HttpOnly`, `Secure=!isDev`. | PASS   |
| Login (admin)              | Response withholds JWT JSON; only `RedirectUrl=/admin`. Still sets the cookie.                           | PASS   |
| Logout                     | `Response.Cookies.Delete("X-Access-Token", …)` with matching cookie options. Frontend clears localStorage, `businessFavorites`, `businessPlus`, caches. | PASS |
| Expired session            | JWT `ValidateLifetime=true` rejects. New `ILogger` debug line, no secret material leaked.                | PASS   |
| Disabled-account fresh request | `[Authorize]` passes (JWT valid), but any endpoint that reads `IUserRepository.GetByIdAsync` + `IsActive` (e.g. `GetMyProfile`, `UpdatePasswordHash`) returns `401`/`Forbid`. | PARTIAL |
| Disabled-account non-user endpoints | Not re-checked per request. A disabled user with a non-expired cookie can still hit non-user endpoints. | **DEFERRED** |
| Role separation            | Login dispatches on `Users.Role`; `ActiveAdmin` policy is authoritative for admin pages; business/user roles are never mixed in a single JWT. | PASS |
| Profile update             | `UpdateMyProfile` writes only to `Profiles.*`. `Users.Email` cannot be changed through this path.        | PASS   |
| Password change            | Optimistic hash swap via `UpdatePasswordHashAsync`; a concurrent change returns `409` and does not corrupt state. | PASS |
| Logout cookie path         | `Path=/`, matching login path, so browsers evict it correctly.                                           | PASS   |
| Frontend session state     | `logout()` clears `AUTH_KEY`, cached profile, favorites, premium state before redirect.                   | PASS   |

Items marked DEFERRED are called out in `COMPLETION_ROADMAP.md`
Phase 3.3 — adding a `Users.SecurityStamp` column and validating it on
every JWT request is the proper way to force immediate invalidation
after a disabled flag, password reset, or email change.

---

## 9. Test results

### Build

- `dotnet build Yerbul.Web/Yerbul.Web.csproj -c Release` →
  **0 errors, 5 warnings** (same baseline as Phase 0.1 + 0.2).
- `dotnet build tests/BackendStabilityChecks -c Release` → 0 errors.

### Existing backend tests (unchanged from Phase 0.2 baseline)

- `YeriConversationChecks` → **48 PASS / 0 FAIL**.
- `CampaignPublicationChecks` → `Campaign publication checks passed.`
- `GlobalExceptionMiddlewareChecks` → `GlobalExceptionMiddleware checks
  passed.`

### JavaScript tests (Node 22.15 built-in `node:test`)

- `node --test tests/*.test.js` → **19 tests pass**, 0 fail.

### New backend stability tests

`dotnet run --project tests/BackendStabilityChecks -c Release` →
**Backend stability checks passed.** (16 assertions):

1. Unknown API path returns 404.
2. Unknown API path body carries `API_ENDPOINT_NOT_FOUND`.
3. Unknown API path has `application/json` content type.
4. SPA fallback still serves `index.html` for non-API paths.
5. SPA fallback body contains `#app` root.
6. `PUT /api/auth/me/email` returns `403`.
7. Email change body carries `EMAIL_VERIFICATION_REQUIRED` code.
8. Email change body carries the localized message.
9. Unauthenticated email change returns `401`, not `403`.
10. Register rate limiter returns `429` after the configured limit.
11. `429` body carries `RATE_LIMITED` code. (×4 assertions across burst)
12. Non-auth endpoints are not affected by the register rate limit.
13. CSRF middleware still blocks cookie-only `PUT` without a custom
    header.

### Live startup verification (fresh PowerShell, no manual env vars)

Running `dotnet run --project Yerbul.Web --urls http://localhost:5681`:

```
Hosting environment: Development
Now listening on: http://localhost:5681
Application started. Press Ctrl+C to shut down.

GET /                         → HTTP 200 (index.html, #app present)
GET /api/does-not-exist-9999  → HTTP 404 {"code":"API_ENDPOINT_NOT_FOUND",...}
GET /api/yeri/status          → HTTP 200
GET /js/app.js                → HTTP 200 (458 289 bytes)
```

### Release publish

`dotnet publish -c Release -o <scratch>` → succeeded.
`find <publish> -name '*.bak*'` → **0 matches** (Phase 0.2 hardening
still effective).

### What was **not** verified at runtime

- Full browser end-to-end click-through of the profile page in a
  real browser (Chromium, Firefox, Safari) — relied on the live
  `GET /` static response and the test suite. **UNVERIFIED** at the
  pixel level.
- Admin forms (CSRF token delivery) under a signed-in admin session —
  no account change was made, no admin login was performed, so this is
  **UNVERIFIED**; the middleware code path is unchanged.
- Real login/register flow against the operational SQL Server — not
  attempted; tests cover the controllers' pre-DB validation and
  rate-limit behaviour without touching the DB.

---

## 10. Remaining limitations

- **F-SESSION-01** (disabled-account invalidation on every request) is
  not fully closed in this phase. A `SecurityStamp` column + a
  `JwtBearerEvents.OnTokenValidated` hook is the proper fix and lands
  in Phase 3.3.
- **F-CTRL-01** — orphan `Yerbul.Web/Controllers/BusinessController.cs`
  is unused by the frontend and returns less data than
  `BusinessesController`. Preserved for this phase; a dedicated cleanup
  PR should delete it.
- **F-ADMIN-01** — `PopupAdsController` and `ReviewsController` still
  return `501` on non-GET and render empty Razor shells. Preserved per
  the task restrictions. Admin nav still shows them; they do not falsely
  claim success for any operation.
- **Rate limits are per-process in-memory.** In a multi-instance
  deployment, a determined attacker gets `N × limit` attempts where
  `N` is the instance count. Distributed limiting (Redis-backed) is a
  Phase 9 / observability concern.
- **Reverse-proxy identity** requires operators to opt in to
  `ForwardedHeaders` with a known-proxies allow-list before the
  anonymous rate-limit key reflects the real client. Not done in this
  phase to avoid introducing a trust decision that is deployment-specific.
- **Admin forms CSRF** was not actively exercised by this phase's test
  suite; reused the existing `[ValidateAntiForgeryToken]` guards on
  admin POSTs.

---

## 11. Dependencies for future phases

- Phase 2 (`IEmailService` + MailKit + SMTP + templates): once live,
  replace `UpdateMyEmail` with a two-step verified flow using the
  reserved `auth-sensitive` rate-limit policy.
- Phase 3.1 (password reset): attach `[EnableRateLimiting("auth-sensitive")]`
  to the two new endpoints; the policy is already registered.
- Phase 3.2 (email verification): same.
- Phase 3.3 (`Users.SecurityStamp`): closes the DEFERRED session-
  invalidation gap. The `JwtBearerEvents.OnTokenValidated` hook can be
  added next to the existing `OnMessageReceived` without re-plumbing.
- Phase 9 (observability): swap `ILoggerFactory`-based debug lines for
  a Serilog or Application Insights sink; the call sites already use
  structured messages (`{Path}`, `{ExceptionType}`) so templates stay
  stable.

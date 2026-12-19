# YerBulGo — Completion Roadmap

Companion to [`PROJECT_AUDIT.md`](./PROJECT_AUDIT.md). Each phase is sized
to be **independently testable and deployable**. Dependencies are listed
explicitly so phases can be reordered where safe.

Complexity tags: **XS** (~hours), **S** (~1 day), **M** (~2–3 days),
**L** (~1 week), **XL** (multi-week).

Legend for change types: 🗄️ = DB migration, 📦 = NuGet, 🔑 = secret /
configuration, 🧩 = backend change, 🖥️ = frontend change,
🛡️ = security control, 🧹 = hygiene.

---

## Execution phase tracker and carried-over acceptance items

The project owner runs delivery in **execution phases** whose numbers differ
from the technical section numbers below. Execution Phase 3 is the
transactional email infrastructure (technical §2 below, documented in
[`EMAIL_INFRASTRUCTURE.md`](./EMAIL_INFRASTRUCTURE.md)). "Execution Phase 9"
and "Execution Phase 11" below refer to that owner numbering, not to the
technical "Phase 9 — Observability" heading.

### Phase 2C partial acceptance items (recorded 2026-12-17, before Execution Phase 3)

Source: [`PHASE_2C_INTEGRATION_REPORT.md`](./PHASE_2C_INTEGRATION_REPORT.md).
None of these items is marked PASS. They must not be dropped; each one
needs an end-to-end scenario before it can be closed.

#### Assigned to Execution Phase 11 — Yeri AI acceptance

- [ ] **Yeri recommendation favorites**: separate end-to-end scenarios for
      every card type, anonymous use and account/session change (only the
      chat search card is FIXED_AND_RETESTED).
- [ ] **Turkish multi-turn conversations**: comparison and location-focus
      follow-ups sometimes return verified text or "no business in this
      order" instead of a structured card; full multi-turn context routing.
- [ ] **Location filter**: every location change and permission-denied
      scenario.
- [ ] **Campaign awareness**: campaign created / ended while a chat is open.
- [ ] **Menu price awareness**: price changed while a chat is open, then a
      new recommendation reflects it.
- [ ] **Approval synchronisation**: business re-enters recommendations after
      approval during an open chat; an old card becomes non-clickable when
      the business is deactivated.
- [ ] **AI factual accuracy**: comprehensive source mapping of free-text
      addresses, hours, services, ratings and distances.
- [ ] **Map and chat synchronisation**: mobile touch equivalent, multi-card
      comparison, periodic refresh while a route is open.
- [ ] **User preferences in ranking**: monthly budget, quietness, Wi-Fi and
      outdoor seating are stored but not all wired into ranking
      (`preferredCategories` already is).
- [ ] **Cross-account isolation in Yeri**: chat cards, location and route
      history cleared after sign-out / sign-in with another account in the
      same browser.
- [ ] **AI empty / error / slow response states**: all states verified.

#### Assigned to Execution Phase 9 — Subscription lifecycle

- [ ] **User Premium cancellation** end-to-end (request → SQL → entitlement
      and badge removal).
- [ ] **Business Plus expiry** end-to-end (entitlement and badge removal
      after `ExpiresAtUtc`).
- [ ] Hook the Execution Phase 3 `PremiumExpiring` / `PremiumExpired`
      email templates into the expiry lifecycle once it exists.

#### Kept with password reset / verification (technical §3.3)

- [ ] **SecurityStamp**: invalidate every session after password or email
      change. F-SESSION-01 inactive-account rejection is already
      FIXED_AND_RETESTED.

---

## Phase 0 — Stop the bleed (Day 1)

Blocks everything else. **Do these first; nothing else ships until done.**

### 0.1 Rotate committed secrets (🔑 🛡️ — XS)

- **Depends on**: nothing.
- **Change**:
  1. Generate a new 256-bit random string → new `JwtSettings.Secret`.
  2. Generate a new Gemini API key.
  3. Replace both in `Yerbul.Web/appsettings.json` with empty strings
     (`""`).
  4. Add fail-fast in `Program.cs` right after `var builder = …`:
     empty secret in non-dev ⇒ throw.
  5. Configure dev to use user-secrets:
     ```
     cd Yerbul.Web
     dotnet user-secrets init
     dotnet user-secrets set "JwtSettings:Secret" "<new>"
     dotnet user-secrets set "GeminiSettings:ApiKey" "<new>"
     ```
  6. Document production path: env vars `JwtSettings__Secret`,
     `GeminiSettings__ApiKey`.
  7. Add to `.gitignore`: `appsettings.*.local.json`, `**/secrets.json`.
- **Files**: `Yerbul.Web/appsettings.json`, `Yerbul.Web/Program.cs`,
  `.gitignore`, `README.md`.
- **Acceptance**:
  - [ ] `git grep -nE '6df7c79a|AQ\.Ab8RN6' HEAD` returns no matches.
  - [ ] App fails to start in `Production` with empty secrets.
  - [ ] App starts in `Development` reading user-secrets.
  - [ ] All pre-existing JWT cookies are invalidated (expected).
- **History scrub (follow-up PR)**: rewrite history with `git filter-repo`
  on a quiet maintenance window, force-push, invalidate all forks.

### 0.2 Baseline repo hygiene (🧹 — S)

- **Depends on**: 0.1 (commit cleanly after secrets are rotated).
- **Change**: move every `*.bak_*` file, `.build_*` and `.stage*_*`
  folder, `*.patch`, `recovered_script_*`, `apply_*.py`, `scratch_menu.js`,
  `all_edits.txt`, etc. into a top-level `.archive/` directory, and add
  `.archive/` to `.gitignore` after committing one "migration" commit.
- **Acceptance**:
  - [ ] `find . -name '*.bak_*' -not -path './.archive/*'` is empty.
  - [ ] `git status` is clean.
  - [ ] Build and tests still green.

### 0.3 Email change requires verification (🧩 🛡️ — S)

- **Depends on**: Phase 2 (email infrastructure). Until then: **disable
  email change** from the UI and return 403 from the endpoint.
- **Acceptance**:
  - [ ] `/api/auth/me/email` returns 403 until Phase 2 ships.
  - [ ] Profile page hides the email-change form.

---

## Phase 1 — Minimal production hardening (Week 1)

Everything here is a prerequisite for a public beta.

### 1.1 Rate limiting on login & register (🧩 — S)

- **Depends on**: 0.1.
- **NuGet**: none (use `Microsoft.AspNetCore.RateLimiting` built in).
- **Change**: fixed-window limiter on `/api/auth/login` and
  `/api/auth/register`, keyed by remote IP; 10/min with slide.
- **Files**: `Yerbul.Web/Program.cs`, `Yerbul.Web/Controllers/AuthController.cs`.
- **Acceptance**:
  - [ ] 11th request in 60 s returns 429.
  - [ ] Legit flows unaffected.

### 1.2 Structured logging (🧩 — S)

- **Depends on**: 0.1.
- **Change**: replace the two `Console.WriteLine` calls in
  `Program.cs:152,157` with `ILogger` scopes; wire up Serilog **or**
  keep built-in logging with a JSON console formatter in production.
- **Files**: `Yerbul.Web/Program.cs`.
- **Acceptance**:
  - [ ] Auth failures logged at `Debug` (dev) / `Information` (prod) with
        correlation id.
  - [ ] No `Console.WriteLine` in `Yerbul.Web/**`.

### 1.3 Scope fallback route away from `/api` (🧩 — XS)

- **Depends on**: none.
- **Change**: `Yerbul.Web/Program.cs:193` — replace with
  ```
  app.MapFallbackToFile("index.html").Add(b =>
      ((RouteEndpointBuilder)b).RoutePattern =
          RoutePatternFactory.Parse("{*path:regex(^(?!api/).*$)}"));
  ```
  or add explicit `MapWhen` guard.
- **Acceptance**:
  - [ ] `GET /api/does-not-exist` returns `404`, not `200 text/html`.

### 1.4 Delete stub admin controllers (🧹 — XS)

- **Depends on**: product decision.
- **Change**: either implement, or remove `PopupAdsController` and
  `ReviewsController` + their Razor shells + nav entries in
  `_AdminLayout.cshtml`. Ship a single clear admin UI.
- **Acceptance**:
  - [ ] No menu link leads to a 501 page.

### 1.5 Audit orphan `BusinessController.cs` (🧹 — XS)

- **Depends on**: none.
- **Change**: inspect; if dead, delete. If live, document and route it.

### 1.6 Ship a small deployment manifest (🧹 — M)

> **Status: implemented** — `Dockerfile`, `deploy/docker-compose.yml` (SQL Server
> with Turkish_CI_AS, tracked migrations via `deploy/migrate.sh`, Mailpit,
> optional Ollama profile), `deploy/appsettings.container.json`,
> `/health/live` + `/health/ready`, opt-in forwarded headers, and
> `docs/BACKUP_RESTORE.md`. See `deploy/README.md`.

- **Depends on**: 0.1, 1.2.
- **Change**: minimal `Dockerfile` for `Yerbul.Web`, `docker-compose.yml`
  with SQL Server, Mailpit, Ollama; a sample `appsettings.Production.json`
  under `deploy/`.
- **Acceptance**:
  - [x] `docker compose up` brings the stack up locally.

---

## Phase 2 — Email infrastructure (Week 2)

The hinge of everything in the user's §6 roadmap.

> **Status (2026-12-17, Execution Phase 3):** implemented. The outbox
> (migration `023_create_email_outbox.sql`, replacing the planned 022 audit
> table: 022 was taken by business view analytics), 12 templates in tr/en/ar,
> MailKit SMTP, Mailpit and Brevo modes. Tests are in
> `tests/EmailInfrastructureChecks` (not `EmailServiceChecks`). See
> [`EMAIL_INFRASTRUCTURE.md`](./EMAIL_INFRASTRUCTURE.md). Brevo delivery is
> still to be verified in staging (needs real credentials and a verified
> domain).

### 2.1 `IEmailService` abstraction (🧩 — S)

- **Depends on**: 0.1.
- **NuGet**: `MailKit` (latest 4.x on NuGet, at least 2 weeks old).
- **Change**:
  - New project folder `Yerbul.Infrastructure/Email/`:
    - `IEmailService` interface (`Task SendAsync(EmailMessage msg, CancellationToken ct)`).
    - `MailKitEmailService` with SMTP settings from
      `EmailSettings:Host/Port/Username/Password/From/UseStartTls`.
    - `EmailTemplate` loader that reads HTML templates from
      `Yerbul.Infrastructure/Email/Templates/*.cshtml` (string templates
      are fine for v1).
  - Register in `Program.cs` based on
    `EmailSettings:Provider = "Mailpit"` (dev) or `"Brevo"` (prod).
- **Config**: `EmailSettings` section in `appsettings.json` with empty
  defaults; real values from user-secrets / env.
- **Acceptance**:
  - [ ] Dev: sending an email lands in Mailpit at `localhost:8025`.
  - [ ] Prod (staging): Brevo SMTP accepts the message.
  - [ ] Integration test in a new `tests/EmailServiceChecks` sends to a
        mock SMTP sink and asserts headers.

### 2.2 Email templates (🧩 — XS each)

- `welcome.html` (post-registration)
- `business-registration-pending.html`
- `business-approved.html`
- `business-rejected.html`
- `email-verify.html`
- `email-change-confirm.html`
- `password-reset.html`
- `password-changed.html`

### 2.3 Email outbox audit table (🗄️ — S, optional)

- **Depends on**: 2.1.
- **Migration**: `022_create_email_outbox.sql` — `SentEmails(Id, UserId,
  Kind, ToAddress, Subject, SentAtUtc, Success, ErrorMessage)`.
- **Acceptance**:
  - [ ] Every `IEmailService.SendAsync` writes exactly one row.

---

## Phase 3 — Password reset & verification (Week 2–3)

### 3.1 Password reset (🗄️ 🧩 🖥️ 🛡️ — M)

- **Depends on**: 2.1.
- **Migration**: `023_create_password_reset_tokens.sql`
  ```
  PasswordResetTokens(
    Id BIGINT IDENTITY PK,
    UserId INT NOT NULL REFERENCES Users(Id),
    TokenHash CHAR(64) NOT NULL,          -- SHA-256(hex) of the token
    IssuedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    ExpiresAtUtc DATETIME2 NOT NULL,
    ConsumedAtUtc DATETIME2 NULL,
    IssuedByIp NVARCHAR(45) NULL,
    UNIQUE (TokenHash)
  );
  CREATE INDEX IX_PasswordResetTokens_User ON PasswordResetTokens(UserId, IssuedAtUtc DESC);
  ```
- **Endpoints**:
  - `POST /api/auth/password/forgot` — always returns 200 regardless of
    whether the email exists (anti-enumeration). Issues a token when the
    email is active.
  - `POST /api/auth/password/reset` — `{token, newPassword}`; verifies
    hash, unexpired, unconsumed; sets password; marks token consumed;
    invalidates existing cookie (short-lived JWT already provides churn,
    but also bump a `SecurityStamp` claim — see 3.3).
- **Frontend**: `wwwroot/js/app.js` — replace `href="#"` on the
  "Şifremi Unuttum" link (line 1805) with real routing to a modal /
  route that posts to `/forgot` and shows a confirmation toast.
- **Security**:
  - 32-byte RNG token, base64url, hashed with SHA-256 before storage.
  - 1-hour expiry (config `PasswordReset:ExpiryMinutes`).
  - Rate limit: 3 requests / 15 min / IP + 3 / 15 min / email.
  - Reset URL: `https://<host>/reset-password?token=<token>`.
- **Acceptance**:
  - [ ] Token used twice → 400.
  - [ ] Token after expiry → 400.
  - [ ] Forgot flow sends an email and returns 200 even for unknown
        addresses.
  - [ ] After reset, old sessions are rejected (via 3.3).

### 3.2 Email verification on signup / email change (🗄️ 🧩 🖥️ — M)

> **Status: implemented** as `025_email_verification.sql` and
> `EmailVerificationService`. Differences from this plan: the link is
> confirmed with `POST /api/auth/email/confirm` after a click on
> `/verify-email` (not a GET), so mail scanners cannot trigger it, and the
> previous address receives an `EmailChanged` notice.

- **Depends on**: 2.1, 0.3.
- **Migration**: `024_create_email_verifications.sql` — similar shape to
  3.1 plus `Kind NVARCHAR(20) CHECK IN ('signup','change')` and
  `NewEmail NVARCHAR(256) NULL` for change flow.
- **Endpoints**:
  - `POST /api/auth/email/verify-start` — triggered on registration and
    on email-change request.
  - `GET /api/auth/email/verify?token=<>` — consumes token, sets
    `Users.EmailConfirmed = 1` or applies the new email.
- **Re-enable** `/api/auth/me/email` to require a verify round-trip
  instead of mutating directly.
- **Acceptance**:
  - [ ] Registration email arrives with a working link.
  - [ ] Clicking the link flips `EmailConfirmed`.
  - [ ] Email change sends to the **new** address and the mail body
        includes the current and target address.

### 3.3 Security-stamp claim for forced session invalidation (🗄️ 🧩 — S)

- **Depends on**: 3.1.
- **Migration**: `025_add_user_security_stamp.sql` —
  `Users.SecurityStamp UNIQUEIDENTIFIER NOT NULL DEFAULT NEWID()`.
- **Change**: embed `security_stamp` claim in every JWT, validate on
  every request via a simple `JwtBearerEvents.OnTokenValidated` hook.
  Bump `SecurityStamp` on password reset and on email change.
- **Acceptance**:
  - [ ] Resetting the password invalidates existing cookies.
  - [ ] No perceivable overhead on authenticated calls (cached per request).

---

## Phase 4 — Google Sign-In (Week 3)

### 4.1 External logins table + OIDC middleware (🗄️ 🧩 🖥️ — L)

- **Depends on**: 3.3.
- **NuGet**: `Microsoft.AspNetCore.Authentication.Google` (included in
  framework; add the Google OIDC handler per standard pattern).
- **Migration**: `026_create_external_logins.sql`
  ```
  ExternalLogins(
    Id INT IDENTITY PK,
    UserId INT NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
    Provider NVARCHAR(20) NOT NULL,       -- 'google'
    ProviderKey NVARCHAR(256) NOT NULL,   -- Google 'sub'
    LinkedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UNIQUE (Provider, ProviderKey)
  );
  ```
- **Endpoints**:
  - `GET /api/auth/google/start` → redirects to Google with state.
  - `GET /api/auth/google/callback` → verifies, looks up
    `ExternalLogins`, creates `Users` row + `Profiles` row if needed,
    issues the normal JWT cookie, redirects to `/`.
- **Linking rules** (from user's roadmap §6):
  - Only link to an **active** account.
  - Only auto-link an existing account when the Google email **matches**
    the account email **and** the account is already email-verified.
  - Otherwise the user must confirm by signing in first, then linking
    from profile.
  - Users that sign up with Google start with `PasswordHash = NULL`
    (DB allows via migration; login endpoint must reject
    password-based login when `PasswordHash IS NULL`).
- **Secrets**: `GoogleSettings:ClientId/ClientSecret`.
- **Acceptance**:
  - [ ] New user signs in with Google → `Users` + `Profiles` created, JWT
        cookie set.
  - [ ] Existing user with matching verified email → linked without
        creating a duplicate.
  - [ ] Login with password on a Google-only account → generic
        "incorrect" message (no leak).
  - [ ] Disabled account → OIDC callback returns a friendly
        "contact support" page.

---

## Phase 5 — Campaign redemption (Week 4–5)

### 5.1 Schema (🗄️ — M)

- **Depends on**: 0.1.
- **Migration**: `027_add_campaign_redemption.sql`
  ```
  ALTER TABLE Campaigns ADD
    IsPremiumOnly BIT NOT NULL DEFAULT 0,
    NewCustomersOnly BIT NOT NULL DEFAULT 0,
    MaxRedemptions INT NULL,
    RedeemedCount INT NOT NULL DEFAULT 0;

  CREATE TABLE CampaignRedemptionCodes (
    Id BIGINT IDENTITY PK,
    CampaignId INT NOT NULL REFERENCES Campaigns(Id) ON DELETE CASCADE,
    UserId INT NOT NULL REFERENCES Users(Id),
    Code CHAR(10) NOT NULL,            -- displayable short code
    CodeHash CHAR(64) NOT NULL,        -- SHA-256(hex) for lookup
    IssuedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    RedeemedAtUtc DATETIME2 NULL,
    RedeemedByBusinessUserId INT NULL REFERENCES Users(Id),
    PremiumBonusApplied BIT NOT NULL DEFAULT 0,
    UNIQUE (CampaignId, UserId),       -- one code per user per campaign
    UNIQUE (CodeHash)
  );
  CREATE INDEX IX_CRC_Campaign ON CampaignRedemptionCodes(CampaignId, RedeemedAtUtc);
  ```

### 5.2 Customer-side issue + QR (🧩 🖥️ — M)

- **Endpoints**:
  - `POST /api/campaigns/{id}/claim` → checks eligibility
    (approved + visible, premium-only gate, new-customer gate via
    `UserBusinessVisits` lookup, capacity via `sp_getapplock`), issues
    a `CampaignRedemptionCodes` row and returns the code + QR payload.
  - `GET /api/campaigns/{id}/code` → re-fetches the user's active code.
- **Frontend**: campaign detail modal shows a QR via `qrcode.js`
  (CDN-pinned); for new-customer-only or premium-only campaigns, show
  an explanatory message instead of a claim button when the user is
  ineligible.

### 5.3 Business-side verify (🧩 🖥️ — M)

- **Endpoints**:
  - `POST /api/businesses/me/campaigns/{campaignId}/verify`
    `{code}` → marks the row `Redeemed`, increments `RedeemedCount`
    atomically under `sp_getapplock`, sets `PremiumBonusApplied = 1`
    if the user is premium and has fewer than 3 redemptions.
- **Frontend**: dashboard page `/business-campaigns/verify` with a code
  input (QR scanner optional — library picked later).
- **Acceptance**:
  - [ ] 1000 concurrent `POST /verify` calls preserve the
        `RedeemedCount <= MaxRedemptions` invariant (load test).
  - [ ] Second use of the same code returns 409.
  - [ ] Expired or paused campaign cannot be redeemed.

### 5.4 Redemption history / stats (🧩 🖥️ — S)

- Customer history under profile; business dashboard stats
  (`SELECT COUNT(*), DATEADD…`).

---

## Phase 6 — Enforce premium benefits (Week 5)

### 6.1 Server-side gates (🧩 — S)

- **Depends on**: 5.1.
- Ad surfaces: `AdService.ShouldShowAds(userId)` returns false when
  `UserPremiumSubscriptions` has an active row.
- Campaign feed: honor `IsPremiumOnly`; non-premium users see only
  non-premium campaigns.
- First-3 bonus: see 5.3.

### 6.2 Gold map marker + featured ordering (🖥️ 🧩 — S)

- **Depends on**: 0.1.
- `GET /api/businesses` already returns `IsPlus`; in `app.js` map layer,
  render a gold marker variant with the business logo at smaller zoom.
- Optional ORDER BY `IsPlus DESC` on list endpoints for "featured"
  visibility.

### 6.3 Frontend feature visibility (🖥️ — S)

- Hide premium-only CTAs for non-premium users; show upsell copy.

---

## Phase 7 — AI menu extraction (follow-up)

### 7.1 Worker service for `MenuSources` queue (🧩 — L)

- **Depends on**: 2.1 (for operator notifications), 0.1.
- New hosted service in `Yerbul.Application` that:
  - Polls `MenuSources WHERE Status = 'pending'`.
  - For PDFs: extract text with `PdfPig` (or `iText`, license-check);
    for images: send to the existing AI client with a structured
    extraction prompt; for URLs: fetch + extract.
  - Writes `ExtractedDataJson`, `DetectedCategoryCount`,
    `DetectedItemCount`, sets `Status = 'ready'` or `'failed'`.
- **Owner-side UI**: preview + edit + "Apply to menu" button that
  transactionally upserts into `MenuCategories` / `MenuItems`.

### 7.2 Admin review (🧩 🖥️ — M)

- Optional admin queue to catch low-confidence extractions.

---

## Phase 8 — Review & moderation (optional, follow-up)

- Implement `Admin/ReviewsController` properly or remove it.
- Content moderation policy for user reviews.

### Future admin business lifecycle

- **Suspension and reactivation:** Admin can suspend an approved business with
  a required reason. The owner can see that reason. Suspended businesses are
  excluded from public discovery. Admin can reactivate them, and every decision
  remains in the history.
- **Rejected application resubmission:** The owner can see the rejection reason,
  correct the same business application and resubmit it. The existing business
  and owner records remain; the application returns to pending approval while
  prior decisions remain visible.
- **Schema work before implementation:** `AdminBusinessDecisions` currently has
  `UX_AdminBusinessDecisions_BusinessId`, allowing only one lifetime decision,
  and `CK_AdminBusinessDecisions_Decision` allows only `approved` or `rejected`.
  Replace the unique business index with a nonunique history index; add an
  application attempt or lifecycle version and decision types for suspension,
  reactivation and resubmission. Store suspension reason and current suspension
  state separately from `IsApproved`; update the public visibility predicate
  consistently across search, detail, campaigns, favorites and Yeri queries.
  Migrate existing decisions without losing their original timestamps or actors.

---

## Phase 9 — Observability & deployment (follow-up)

- Structured JSON logs to a sink (Seq / Application Insights).
- Health endpoint (`/health`) with DB + Ollama + SMTP checks.
- CI workflow: `dotnet build`, three test projects, lint.
- Backup & restore runbook for SQL Server.

---

## Phase 10 — Frontend decomposition (optional, long-term)

- Split `wwwroot/js/app.js` by route (auth, map, profile, business
  dashboard, menu, campaigns, Yeri). No framework swap — just module
  boundaries. Keep MapLibre + vanilla.
- Bundle with esbuild or keep ES modules.

---

## Dependency graph

```
0.1 Secrets ───────────────────────────────────────────────── required by everything else
 │
 ├── 0.2 Hygiene
 │
 ├── 0.3 Disable email change ───┐
 │                                │
 ├── 1.1 Rate limit               │
 ├── 1.2 Logging                  │
 ├── 1.3 Fallback scope           │
 ├── 1.4/1.5 Stubs / orphan       │
 ├── 1.6 Deploy manifest          │
 │                                │
 └── 2.1 IEmailService ───┬──────▶│
                          │        │
                          ├── 2.2 Templates
                          ├── 2.3 Outbox
                          │
                          └── 3.x Password reset / verification
                                   │
                                   └── 3.3 Security stamp
                                            │
                                            └── 4.x Google sign-in
                                                     │
                                                     └── 5.x Campaign redemption
                                                              │
                                                              └── 6.x Premium enforcement
                                                                       │
                                                                       └── 7.x Menu AI
```

---

## Testing strategy

- Keep the three existing `tests/*Checks` console runners green at every
  phase. Add new `Checks` projects per feature instead of a single
  xUnit solution to match the project convention.
- Add `tests/EmailServiceChecks` in Phase 2.
- Add `tests/PasswordResetChecks` and `tests/EmailVerificationChecks` in
  Phase 3.
- Add `tests/GoogleLinkingChecks` in Phase 4 (mock the OIDC token).
- Add `tests/CampaignRedemptionChecks` + a SQL script
  `tests/campaign-redemption-concurrency.sql` in Phase 5.
- Add a nightly or pre-release **manual QA pass** against
  `PROJECT_AUDIT.md §14` (the "still unverified" list).

---

## Final production-readiness checklist

- [ ] F-SEC-01 fully fixed; history scrubbed; new secrets live.
- [ ] `IEmailService` wired, Mailpit (dev) + Brevo (prod) green.
- [ ] Password reset + email verification round-trips work end-to-end.
- [ ] Google sign-in working; account linking rules hold under the
      documented matrix.
- [ ] Campaign redemption load-tested; capacity invariant holds.
- [ ] Premium benefits are enforced server-side, not just rendered.
- [ ] Rate limits in place on auth endpoints.
- [ ] Structured logs flowing to a central sink.
- [ ] Health endpoint green against DB, Ollama, SMTP.
- [ ] Mobile layout verified on at least iOS Safari + Android Chrome.
- [ ] Accessibility: axe pass on `/`, `/auth`, `/business-detail/:id`,
      `/ai-chat`, `/profile`, `/admin`.
- [x] `.bak_*`, `.build_*`, `.stage*` directories removed from the repo.
- [x] Deployment manifest (`Dockerfile`, compose) in `deploy/`.
- [x] Backup and restore runbook for SQL Server committed to `docs/`.
- [ ] Every item in `PROJECT_AUDIT.md §14` is either ✅ verified or
      consciously deferred with a ticket.

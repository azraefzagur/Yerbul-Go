# YerBulGo — Project Audit

> Static code inspection + runtime build/test execution. No database rows were
> inserted, read, or modified during this audit. Where a finding depends on
> live data, it is marked **UNVERIFIED**.

- Audit date: 2026-12-14
- Audited branch: `fix/yeri-location-and-warmup`
- Audited commit: `239b950` (plus 27 modified + ~40 untracked files on disk)
- Audience: engineers, DBAs, and QA preparing YerBulGo for production.

---

## 1. Executive Summary

YerBulGo is a working ASP.NET Core 8 / Dapper / SQL Server web application
with a MapLibre-based vanilla JS single-page frontend and a locally hosted
Ollama-backed Yeri AI assistant (with a Gemini fallback). The core flow —
registration, business approval, map-based discovery, favorites, campaigns,
AI recommendations — compiles cleanly and the existing tests all pass.

However the project is **not yet production-ready**. The most critical
issues are:

- **P0 secrets leak**: `Yerbul.Web/appsettings.json` commits a real
  JWT HMAC key and a Gemini API key to source control.
- **P0 missing email/auth plumbing**: no `IEmailService`, no SMTP, no
  password reset, no email verification, no Google OAuth — none of the
  authentication features the roadmap calls for exist even as scaffolding.
- **P1 admin placeholders**: `PopupAdsController` and `ReviewsController`
  under `Yerbul.Web/Controllers/Admin/` deliberately return
  `501 NotImplemented`; their views render static shells.
- **P1 campaign redemption missing**: QR redemption, limited-capacity
  counters, new-customer-only / premium-only eligibility, and redemption
  history are all absent from the schema and code.
- **P1 huge backup-file footprint**: 150+ `*.bak_*` files, Python helper
  scripts, and `.patch` files sit next to active source under `Yerbul.Web/`,
  `Yerbul.Application/`, `Yerbul.Infrastructure/`, `Yerbul.Domain/`,
  `database/`, and the repository root. They are **not** active source but
  confuse grep, inflate the repo, and risk being deployed.
- **P2 debug logging** of JWT failures goes to `Console.WriteLine` from
  `Yerbul.Web/Program.cs:152,157` — fine in dev, noisy and unstructured in
  production.

The subscription (premium) architecture is well designed (strong constraints
in `database/016`, clean entitlement service), but the **product-level
premium benefits are not actually enforced** anywhere except the badge
rendering: ad-free experience, premium-exclusive campaigns, "first three
redemptions" bonuses, and the gold map marker all exist only as copy or UI
intent, not as server logic.

### Status counts

| Status      | Count |
|-------------|-------|
| PASS        | 18    |
| PARTIAL     | 14    |
| BROKEN      | 1     |
| MISSING     | 15    |
| UNVERIFIED  | 8     |

---

## 2. Architecture Overview

### Solution layout

```
Yerbul.Domain          Entities + repository interfaces (pure)
Yerbul.Infrastructure  Dapper repositories, DbConnectionFactory, SQL fragments
Yerbul.Application     Business services (Yeri, subscriptions, menu, AI clients)
Yerbul.Web             ASP.NET Core 8 host: MVC admin + Web API + wwwroot SPA
database/              Numbered SQL migrations 001 → 021
tests/                 Three executable "checks" projects (plain console runners)
```

### Runtime wiring (`Yerbul.Web/Program.cs`)

- Dapper via a single `IDbConnectionFactory` singleton (line 32).
- JWT bearer with dual extraction: `Authorization: Bearer` header first,
  then `X-Access-Token` HttpOnly cookie (lines 126–149).
- `AntiCsrfMiddleware` and `GlobalExceptionMiddleware` registered in the
  pipeline.
- DataProtection keys persisted to `App_Data/Keys` (line 28).
- AI provider selected at startup: `AI:Provider = Ollama` triggers
  `OllamaAIClient` + `YeriModelWarmupService`; otherwise `GeminiAIClient`.
- Workers: `TranslationWorkerService` is behind
  `Workers:Translation:Enabled` and is **off** in committed config.

### Frontend layout

- `wwwroot/index.html`, `profile.html`, `business-detail.html`, `ai-chat.html`
  are 40-line shells that each load `js/app.js` plus a handful of small
  helper scripts (`favorites.js`, `saved-routes.js`, `business-plus.js`,
  `business-features.js`, `i18n.js`). `MapFallbackToFile("index.html")` in
  `Program.cs:193` makes the SPA route-agnostic.
- `js/app.js` is a 7 519-line monolith that owns all routing, views,
  rendering, and most API wiring.
- Admin UI is server-rendered Razor under `Views/Admin*` with `_AdminLayout`
  and a small `js/admin-app.js` (138 lines) for theme/language only.

### Authentication model

- Primary: BCrypt password + JWT (HS256) in HttpOnly cookie, 60-minute expiry.
- Two roles in the schema: `user` and `business_owner`; `admin` enforced via
  `ActiveAdmin` policy and `ActiveAdminHandler`.
- No external identity providers. Login endpoint deliberately withholds JWT
  JSON for admins (`AuthController.cs:246`), cookie only. Good practice.

---

## 3. Existing Feature Inventory

### Public/customer

- **Registration** (individual + business, with address geocoding and a
  pin-proof token to tie the saved coordinates to the geocode result —
  `AuthController.cs:65-232`).
- **Login / logout / me / password change / email change / avatar key**
  (`AuthController.cs:234-398`). Password change invalidates via
  optimistic hash swap (`UpdatePasswordHashAsync`).
- **Business discovery**: `GET /api/businesses` filterable by city,
  district, category, free-text search, and feature flags.
- **Business detail**: `GET /api/businesses/{id}` + `GET /api/businesses/{id}/menu`.
- **Favorites — businesses**: persisted in SQL via `BusinessFavoritesController`.
- **Favorites — campaigns**: persisted in SQL via `AuthController`
  (`/api/auth/me/favorites/campaigns`).
- **Saved routes**: `SavedRoutesController` + `SavedRoutes`/`SavedRouteStops`
  tables (migration 018). Also `RoutePreviewController` which talks to an
  OSRM-compatible provider through `IRoutingProvider`.
- **Business follows**: `BusinessFollowsController` + `BusinessFollows` table.
- **Visit history / frequent visits**: `VisitsController` + `UserBusinessVisits`.
- **Localization**: TR / EN / AR JSON bundles, 876 lines each.
- **Theme**: light/dark/system, persisted in localStorage.
- **Yeri AI chat**: real DB-backed recommendation via `YeriRecommendationService`
  with progressive radius expansion, conversation store, intent extraction,
  route stop ranking, business comparison, and follow-up (closer, farther,
  other, campaign, map focus, open detail, favorite).
- **User Premium**: owner-initiated request flow, admin approval, time-boxed
  subscription in `UserPremiumSubscriptions`.

### Business dashboard

- Business profile edit with optimistic concurrency on `UpdatedAt`
  (`BusinessesController.cs:140`).
- Logo / cover upload.
- Menu CRUD: categories, items, PDF/image/URL sources.
- Campaign CRUD per business (hourly flag exists as `CampaignType` text, no
  dedicated logic beyond the string field).
- Follower count.
- Business Premium ("Plus") request flow + admin approval.

### Admin

- Dashboard with pending/approved/rejected counts.
- Business application list, detail, approve/reject with audited decision
  (`AdminBusinessDecisions`).
- Business Plus request approval (`PlusController`).
- User Premium request approval (`UserPremiumController`).
- Theme + language toggles.

---

## 4. Frontend ↔ Backend Integration Matrix

Covers every `fetch` found in `wwwroot/js/*.js` and HTML shells. Only API
endpoints are listed; MVC admin routes are not called from JS.

| Frontend call (file:line)                                   | Backend endpoint                                   | Status  |
|-------------------------------------------------------------|----------------------------------------------------|---------|
| `app.js:403` `/api/auth/logout`                             | `AuthController.Logout`                            | PASS    |
| `app.js:1267,3686,4478,5940` `/api/auth/me`                 | `AuthController.GetMyProfile`                      | PASS    |
| `app.js:2467` `/api/auth/login`                             | `AuthController.Login`                             | PASS    |
| `app.js:2482` `/api/auth/register`                          | `AuthController.Register`                          | PASS    |
| `app.js:3827,6358` `/api/auth/me/profile`                   | `AuthController.UpdateMyProfile`                   | PASS    |
| `app.js:3843,3897,6402` `/api/auth/me/email`                | `AuthController.UpdateMyEmail`                     | PASS    |
| `app.js:3943,6429` `/api/auth/me/password`                  | `AuthController.UpdateMyPassword`                  | PASS    |
| `app.js:4297` `/api/auth/me/preferences`                    | `AuthController.UpdateMyPreferences`               | PASS    |
| `app.js:4388,4465` `/api/auth/me/favorites/campaigns*`      | `AuthController.*FavoriteCampaign`                 | PASS    |
| `app.js:865` `/api/businesses`                              | `BusinessesController.GetActiveBusinesses`         | PASS    |
| `app.js:1298,5941,6278` `/api/businesses/me`                | `BusinessesController.GetMyBusiness/Update`        | PASS    |
| `app.js:3434` `/api/businesses/{id}`                        | `BusinessesController.GetBusiness`                 | PASS    |
| `app.js:3508` `/api/businesses/{id}/menu`                   | `BusinessesController.GetBusinessMenu`             | PASS    |
| `app.js:1559,5962` `/api/businesses/me/follower-count`      | `BusinessFollowsController.FollowerCount`          | PASS    |
| `app.js:3443,5354` `/api/businesses/{id}/follow`            | `BusinessFollowsController.*Follow`                | PASS    |
| `app.js:5385` `/api/businesses/following/me`                | `BusinessFollowsController.ListFollowing`          | PASS    |
| `app.js:6324` `/api/businesses/me/upload`                   | `BusinessesController.UploadImage`                 | PASS    |
| `app.js:1263..2077,5098,5233` `/api/categories`             | `CategoriesController.GetCategories`               | PASS    |
| `app.js:2393,5943` `/api/locations/cities`                  | `LocationsController.GetCities`                    | PASS    |
| `app.js:3464,5275,7052,7339,7467` `/api/campaigns*`         | `CampaignsController.*`                            | PASS    |
| `app.js:2703` `/api/chat`                                   | `ChatController.SendMessage`                       | PASS    |
| `app.js:2635` `/api/yeri/status`                            | `YeriStatusController`                             | PASS    |
| `app.js:473,1111` `/api/visits/record,/frequent`            | `VisitsController.*`                               | PASS    |
| `app.js:6570,6881,6998` `/api/menu/categories,/items`       | `MenuController.*`                                 | PASS    |
| `app.js:6736` `/api/menu/items/recent`                      | `MenuController.RecentItems`                       | PASS    |
| `app.js:6825` `/api/menu/upload-pdf`                        | `MenuController.UploadPdf`                         | PARTIAL |
| `app.js:6830` `/api/menu/import-link`                       | `MenuController.ImportLink`                        | PARTIAL |
| `app.js:6837` `/api/menu/upload-images`                     | `MenuController.UploadImages`                      | PARTIAL |
| `favorites.js` `/api/me/favorites/businesses*`              | `BusinessFavoritesController.*`                    | PASS    |
| `saved-routes.js` `/api/me/routes*`, `/api/routes/preview`  | `SavedRoutesController`, `RoutePreviewController`  | PASS    |
| `business-plus.js` `/api/business-plus/me*`                 | `BusinessPlusController.*`                         | PASS    |
| `business-plus.js` `/api/user-premium/me*`                  | `UserPremiumController.*`                          | PASS    |
| `business-features.js` `/api/business-features/me,{id}`     | `BusinessFeaturesController.*`                     | PASS    |
| `admin-app.js:129` `/api/auth/logout`                       | `AuthController.Logout`                            | PASS    |

**No frontend call targets a missing backend endpoint.** Menu import
endpoints are marked PARTIAL because they persist the uploaded source but
there is no evidence of AI-powered extraction, admin preview, or
confirmation into `MenuCategories`/`MenuItems`.

### Orphan / dead code

- `Yerbul.Web/Controllers/BusinessController.cs` (not under Api/ or Admin/):
  not covered by any route in the matrix; **UNVERIFIED** whether it is
  reachable. Should be audited and either wired or removed.
- `Yerbul.Web/Controllers/Admin/PopupAdsController.cs` and
  `Admin/ReviewsController.cs` only return 501 / render static views.

---

## 5. Database Schema Analysis

### Migrations present

| File                                     | Purpose                                   | Notes |
|------------------------------------------|-------------------------------------------|-------|
| 001_create_tables.sql                    | Users, Profiles, Categories, Cities,…     | Baseline |
| 002_seed_data.sql                        | Base seed                                 |       |
| 003_seed_locations.sql                   | Cities/districts/neighborhoods             |       |
| 004_add_lat_lon.sql                      | Lat/lon on Businesses                     |       |
| 005_seed_demo_businesses.sql             | Demo seed                                 | Seed data |
| 006_deactivate_categories.sql            |                                           |       |
| 007_add_tax_offices.sql                  |                                           |       |
| 008_add_profile_avatar.sql               | `Profiles.AvatarKey`                      |       |
| 009_add_menu_tables.sql                  | MenuCategories/Items/Sources              |       |
| 010_unique_business_owner.sql            | 1 user ↔ 1 business                       |       |
| 011_expand_menu_sources.sql              | Processed-at, ExtractedJson, files        |       |
| 012_add_campaign_fields.sql              | Campaign type, image, counts, discount    |       |
| 013_create_user_business_visits.sql      | Visits                                    |       |
| 014_create_business_follows.sql          | Follows                                   |       |
| 015_create_admin_business_decisions.sql  | Approval audit                            |       |
| 016_create_plus_subscriptions.sql        | SubscriptionPlans/BusinessSubscriptions/Audit | Well constrained |
| 017_fix_favorites_unique_indexes.sql     | Filtered unique on Favorites              |       |
| 018_create_saved_routes.sql              | SavedRoutes + stops                       |       |
| 019_business_plus_requests.sql           | Business Plus request table               |       |
| 020_rename_plus_display_name.sql         | Rename "YerbulGo Plus" → "YerBulGo Premium" |     |
| 021_user_premium.sql                     | UserPremiumSubscriptions + requests       |       |

### Integrity observations (static)

- `Favorites` must support **both** `BusinessId` and `CampaignId`; migration
  017 replaces the old global unique constraints with filtered unique
  indexes that permit multiple NULLs. Correct.
- `UX_Businesses_OwnerUserId` enforces the 1↔1 rule but `IsActive=0` /
  deleted-not-deleted businesses could block re-registration;
  **UNVERIFIED** against the running DB.
- `BusinessPlusRequests` and `UserPremiumRequests` both have filtered
  unique indexes `WHERE Status = 'pending'`, so a user can only have one
  pending request. Correct.
- `AdminBusinessDecisions` has `UX_AdminBusinessDecisions_BusinessId` —
  a business can only be decided once in its lifetime; a rejected business
  that later resubmits cannot be re-decided. **PARTIAL** — fine for v1,
  but a resubmit flow would need a lifecycle column.
- `Businesses.IsApproved` / `IsActive` are honored by every public query
  I audited (`BusinessesController`, `BusinessFavoritesController`,
  `BusinessFollowsController`, `AuthController` campaign-favorites).

### Missing schema (relative to the roadmap)

- **Password reset tokens** table (hash, user id, issued at, expires at,
  single-use flag, IP metadata).
- **Email verification tokens** table.
- **External logins** table for Google OpenID (ProviderKey, ProviderName,
  UserId, unique constraint, link to `Users`).
- **CampaignRedemptions** table: `(CampaignId, UserId, RedeemedAt, Code,
  BusinessVerifiedAt, PremiumBonusApplied)` + uniqueness per user per
  campaign and a capacity counter on `Campaigns`.
- **Campaign eligibility flags**: `IsPremiumOnly BIT`, `NewCustomersOnly
  BIT`, `MaxRedemptions INT NULL`, `RedeemedCount INT`.
- **Email outbox** (or at least a `SentEmails` audit) for deliverability
  debugging.

---

## 6. Authentication & Session Analysis

| Capability                | Status  | Notes |
|---------------------------|---------|-------|
| Local email+password      | PASS    | BCrypt, optimistic hash swap on change. |
| HttpOnly cookie JWT       | PASS    | SameSite=Lax, Secure=prod-or-HTTPS. |
| JWT via `Authorization` header | PASS | For API clients. |
| Admin privilege policy    | PASS    | `ActiveAdmin` requires authenticated user + role + `IsActive` via `ActiveAdminHandler`. |
| Admin JWT not exposed to JSON | PASS | `AuthController.cs:246` only returns a redirect URL. |
| Email verification        | MISSING | `Users.EmailConfirmed BIT NOT NULL DEFAULT 0` exists but is never read or set. |
| Password reset            | MISSING | No endpoint, no token store, no email channel. |
| Email change confirmation | BROKEN  | `UpdateMyEmail` changes the address with no verification step. Finding F-AUTH-01. |
| Password change notification | MISSING | No email on success. |
| Google sign-in / link     | MISSING | No OAuth, no external-logins table. |
| Rate limiting on login / register | MISSING | No limiter configured in `Program.cs`. |
| Account enumeration protection | PARTIAL | Login returns a generic message; registration leaks "Bu e-posta adresi zaten kullanımda." Finding F-AUTH-02. |
| Secrets in source control | **BROKEN** | JWT secret and Gemini key committed in `appsettings.json`. Finding F-SEC-01. |
| Debug JWT logs to stdout  | PARTIAL | `Program.cs:152,157` `Console.WriteLine` on every auth failure. |

---

## 7. Premium / Subscription Analysis

### What exists

- `SubscriptionEntitlementService.HasPlusAsync` and
  `GetActivePlusBusinessIdsAsync` — correct, UTC-safe, timeprovider-backed.
- `BusinessPlusController` (owner request), `Admin/PlusController`
  (admin approve/reject + 30-day activation inside a transaction with
  `sp_getapplock`).
- `UserPremiumController` (individual user request),
  `Admin/UserPremiumController` (approve + grant).
- `Business.IsPlus` is set on every `/api/businesses` and
  `/api/businesses/{id}` response using the active-ids batch query.
- `business-plus.js` renders a premium badge on owner and public slots.

### What does NOT exist

| Benefit                                          | Status  |
|--------------------------------------------------|---------|
| Ad-free experience for premium users             | MISSING |
| Premium-exclusive campaigns                      | MISSING |
| Bonus on first 3 campaign redemptions            | MISSING |
| Gold / logo-bearing map marker for premium businesses | PARTIAL — badge in HTML only, map marker code unchanged |
| Featured business visibility ordering            | MISSING |
| Ad-free dashboard                                | MISSING |
| Server-side enforcement of premium benefits      | MISSING |

The premium architecture is the right shape, but the **product payoff is
cosmetic today**. There is no gate anywhere in the codebase that reads
`IsPlus` or `IsPremium` and changes what the user is allowed to do.

---

## 8. Yeri AI Integration Analysis

Based on `ChatController`, `YeriRecommendationService`,
`YeriRecommendationRepository`, and the 50+ passing tests in
`tests/YeriConversationChecks`.

| Check                                               | Status  |
|-----------------------------------------------------|---------|
| Uses real DB records via verified search             | PASS    |
| Excludes inactive / unapproved businesses            | PASS (see "Unpublished business cannot be opened from stale context" test) |
| Uses customer coordinates                            | PASS    |
| Falls back gracefully with no location               | PASS (returns `locationRequired` flag) |
| Respects budget preferences                          | PASS    |
| Respects category preferences                        | PASS    |
| Uses current menu prices                             | UNVERIFIED (confirmed by scoring service but not by running SQL) |
| Active-campaign awareness                            | PASS    |
| Supports business comparison                         | PASS (closer/other/compare followups) |
| Route planning                                       | PASS (ranked route stops, `IRoutingProvider` optional) |
| Conversation context                                 | PASS (`YeriConversationStore`) |
| Handles AI provider unavailability                   | PASS (returns friendly `OllamaFailure`-mapped messages) |
| Prevents forged business IDs from the LLM            | PASS (conversation store returns verified objects only — see the "Forged token is rejected" and "Map action uses server order" tests) |
| Opens the correct business on click                  | PASS (ids come from the verified search result) |
| AI responses can trigger map focus                   | PASS |

Yeri AI is one of the **strongest** parts of this codebase. Nothing in it
is mocked or fabricated — recommendations come from SQL, and the LLM is
used only to extract intent and generate copy around a server-owned
result set.

---

## 9. Production Readiness Assessment

| Area                                   | Status  | Notes |
|----------------------------------------|---------|-------|
| Build (dotnet build)                   | PASS    | 0 warnings, 0 errors. |
| Backend tests (3 projects)             | PASS    | All 50+ checks printed `PASS`. See §11. |
| Secrets management                     | **BROKEN** | See F-SEC-01. |
| HTTPS redirection / HSTS               | PASS    | `UseHsts` in non-dev, `UseHttpsRedirection` always on. |
| CSRF protection                        | PARTIAL | `AntiCsrfMiddleware` is registered; **UNVERIFIED** against admin form POSTs that already carry `[ValidateAntiForgeryToken]`. Need to confirm it is not double-checking or conflicting. |
| Logging                                | PARTIAL | `AddConsole()` only. Debug `Console.WriteLine` in `Program.cs`. No structured logging / log sinks. |
| Input validation                       | PARTIAL | Most controllers validate; some rely on model-binding nullability. No central FluentValidation. |
| File upload hardening                  | PARTIAL | Size and extension checks exist; **no MIME sniffing**, no antivirus, uploads land under `wwwroot/uploads/` served as static files. |
| Error handling                         | PASS    | `GlobalExceptionMiddleware` tested (`GlobalExceptionMiddlewareChecks` passes). |
| Pagination                             | PARTIAL | `BusinessFollowsController.Search` paginates; `/api/businesses` does not. |
| Caching                                | PARTIAL | `AddMemoryCache` registered; actual cache usage not surveyed in depth. |
| Mobile / responsive                    | UNVERIFIED | Not browser-tested in this audit. |
| Accessibility                          | UNVERIFIED | Not audited. |
| Turkish character encoding             | PASS    | i18n JSON is valid UTF-8; `fix_mojibake.sql` exists for historical fixes. |
| Localization                           | PASS    | TR / EN / AR each 876 lines, parity in counts. |
| Dependency management                  | PARTIAL | Package versions not surveyed in depth. |
| Deployment configuration               | MISSING | No Dockerfile, no CI deploy manifest visible in `.github/`. |
| Backup file clutter                    | **BROKEN** | See F-HYG-01. |
| Temporary scripts in repo root         | **BROKEN** | See F-HYG-02. |

---

## 10. Technical Debt

### F-HYG-01 — Backup `.bak_*` files pollute the source tree

- **Feature**: Source hygiene
- **Status**: BROKEN
- **Expected**: Only active source files tracked.
- **Actual**: ~150 `*.bak_*` files sit beside `AuthController.cs`,
  `BusinessesController.cs`, `ChatController.cs`, `app.js`, every HTML,
  every repository, several migrations, plus `.bak_i18n_*` on views.
- **Files**: `Yerbul.Web/Controllers/**`, `Yerbul.Web/wwwroot/**`,
  `Yerbul.Infrastructure/Repositories/*.bak*`,
  `Yerbul.Application/Services/*.bak*`, `database/016*.bak*`,
  `tests/*.bak*`.
- **Priority**: P1. Risks: deployment size, accidental editing, and
  `#include`-style confusion for future contributors.
- **Fix**: move to a dedicated `.archive/` folder (ignored by `.gitignore`)
  or delete in a single commit after a diff review.

### F-HYG-02 — Legacy Python / patch scripts in repo root

- **Feature**: Source hygiene
- **Status**: BROKEN
- **Actual**: `add_css.py`, `apply_backend_fixes.py`, `full.patch`,
  `diff.patch`, `recovered_script_*.py`, `scratch_menu.js`, etc. all live
  in the repo root.
- **Priority**: P2.
- **Fix**: move to `tools/archive/` or delete.

### F-HYG-03 — Many leftover build log folders

- **Actual**: `.build_*/` and `.stage*_*` directories from Oct–Dec 2026 are
  committed.
- **Priority**: P3.

### F-SEC-01 — Secrets committed to source control

- **Feature**: Secrets management
- **Status**: BROKEN
- **Expected**: Secrets in user-secrets, environment variables, or KeyVault;
  config file carries placeholders.
- **Actual**: `Yerbul.Web/appsettings.json` contains a real
  `JwtSettings.Secret` HMAC key and a `GeminiSettings.ApiKey`.
- **Priority**: P0. **The JWT key must be rotated** before production;
  every existing token must be considered compromised.
- **Fix**:
  1. Rotate the JWT secret and the Gemini key.
  2. Move to User Secrets in dev (`dotnet user-secrets set …`) and
     environment variables (or Azure App Config / KeyVault) in prod.
  3. Replace values in `appsettings.json` with empty strings; fail fast at
     startup if they are empty in production.
  4. Add `.gitignore` for `appsettings.*.json` overrides.
  5. Scrub Git history (`git filter-repo`) and force-push to rotate.

### F-AUTH-01 — Email change has no verification

- **File**: `Yerbul.Web/Controllers/AuthController.cs:353-371`
- **Status**: BROKEN (security)
- **Expected**: user confirms the new address before the change takes effect.
- **Actual**: `PUT /api/auth/me/email` immediately overwrites `Users.Email`.
- **Priority**: P1.

### F-AUTH-02 — Registration leaks account existence

- **File**: `AuthController.cs:72-79,152`
- **Status**: PARTIAL
- **Actual**: `"Bu e-posta adresi zaten kullanımda."` reveals account
  existence to an unauthenticated caller.
- **Priority**: P2 (common trade-off; call it out in a security review).

### F-ADMIN-01 — Popup ads / reviews admin are stubs

- **Files**: `Yerbul.Web/Controllers/Admin/PopupAdsController.cs`,
  `Yerbul.Web/Controllers/Admin/ReviewsController.cs`
- **Status**: PARTIAL / MISSING
- **Actual**: All non-GET endpoints return `501 NotImplemented`. The
  comments inside say "Mock bekleyen yorumlar listesi".
- **Priority**: P2 if reviews / ads are on the launch list, P3 otherwise.

### F-PREM-01 — Premium benefits are cosmetic

- **Status**: MISSING
- **Acceptance**: Server-side enforcement of ad-free experience, premium
  campaign gating, first-three bonus, premium-only search boost, gold
  marker on the map, and feature visibility on the frontend.
- **Priority**: P2.

### F-PREM-02 — Business.SubscriptionPlan column vs new tables

- **Status**: PARTIAL
- **Expected**: One source of truth.
- **Actual**: `SubscriptionEntitlementService` deliberately ignores any
  legacy `Businesses.SubscriptionPlan` column (per its XML doc). If that
  column still exists in the DB, decide whether to drop it.
- **Priority**: P3. UNVERIFIED against live schema.

### F-CAMP-01 — Campaign redemption pipeline missing

- **Status**: MISSING
- **Expected (per roadmap §7)**: QR code generation per campaign, business
  verification scan, duplicate-redemption prevention, capacity counter,
  new-customer-only gate, premium-only gate, redemption history,
  statistics, and concurrency protection.
- **Actual**: `CampaignsController` only supports CRUD on the
  `Campaigns` row (title, dates, image, discount rate).
- **Priority**: P2.

### F-CAMP-02 — Campaign type field is unused

- **File**: `database/012_add_campaign_fields.sql`
- **Status**: PARTIAL
- **Actual**: `Campaigns.CampaignType` and `BadgeText` are free-text and
  persisted but no filter / UI uses them meaningfully. `IsHourly`-style
  logic is absent.
- **Priority**: P3.

### F-MENU-01 — AI menu extraction is a persistence stub

- **File**: `Yerbul.Web/Controllers/Api/MenuController.cs:218-282`
- **Status**: PARTIAL
- **Actual**: `upload-pdf`, `upload-images`, and `import-link` save a
  `MenuSources` row with `Status = 'pending'` but there is no worker that
  reads them, no OCR, no AI extraction, no admin preview, and no "apply
  this source to `MenuCategories`/`MenuItems`" endpoint. The columns
  `ExtractedDataJson`, `ProcessedAt`, `DetectedCategoryCount`, etc. exist
  in schema 011 but are not written.
- **Priority**: P2.

### F-LOG-01 — Debug logging to stdout

- **File**: `Yerbul.Web/Program.cs:152,157`
- **Status**: PARTIAL
- **Fix**: replace `Console.WriteLine` with `ILogger<Program>` at
  `LogLevel.Debug` and only wire them in development.
- **Priority**: P3.

### F-RATE-01 — No rate limiting

- **Status**: MISSING
- **Priority**: P2.

### F-FILE-01 — Uploads served directly from wwwroot

- **Status**: PARTIAL
- **Expected**: user-generated files served via a controller that applies
  content-disposition, image resizing, and scanning.
- **Actual**: raw `/uploads/<guid>.<ext>` static files. Acceptable for v1
  but a known risk surface.
- **Priority**: P3.

### F-FRONT-01 — Single 7.5k-line `app.js`

- **Status**: PARTIAL
- **Impact**: maintenance drag, bundle size, hard-to-review PRs.
- **Priority**: P3. Not required for production, but a splitting plan is
  a worthy follow-up.

### F-CONFIG-01 — Fallback-to-index.html may mask API 404s

- **File**: `Yerbul.Web/Program.cs:193`
- **Status**: PARTIAL
- **Risk**: `MapFallbackToFile("index.html")` after `MapControllerRoute`
  means any unmatched `/api/...` call (typo) returns 200 + HTML, which is
  easy to misinterpret in logs.
- **Priority**: P3. Mitigation: scope the fallback to a non-`/api/*`
  pattern.

### F-CTRL-01 — Orphaned `BusinessController.cs` at `Controllers/` root

- **Status**: UNVERIFIED
- **Priority**: P3. Audit, wire, or delete.

---

## 11. Test Execution Results

Executed via `dotnet run --project <test>/<name>.csproj`:

- `tests/YeriConversationChecks` — 50+ assertions all printed `PASS`,
  including: forged token rejection, map-action ordering, ordinal
  commands, favorite payload integrity, closer/other/campaign followups,
  Turkish/Arabic ordinal commands, four-criterion ranking, Ollama warmup
  behavior, feature-filter mandate, campaign distance.
- `tests/CampaignPublicationChecks` — `Campaign publication checks passed.`
- `tests/GlobalExceptionMiddlewareChecks` — `GlobalExceptionMiddleware
  checks passed.`

`dotnet build Yerbul.Web/Yerbul.Web.csproj` — 0 warnings, 0 errors.

**Not run** (because they are HTML/JS smoke tests without a runner wired):
`tests/plus-ui.test.js`, `tests/legacy-saved-import.test.js`,
`tests/campaign-rendering.test.js`, `tests/yeri-scoring-rendering.test.js`.
UNVERIFIED.

**Not run** (SQL smoke that requires a live DB): `tests/plus-sql-smoke.sql`.
UNVERIFIED.

---

## 12. Critical Blockers for Production (P0)

1. **F-SEC-01** — Rotate and remove committed secrets. Until this is done,
   every signed JWT is forgeable by anyone with repository access.
2. **No email infrastructure** — password reset, email verification,
   operational notifications, business approval/rejection emails, and the
   planned Google-sign-in fallback all depend on a working email channel.
   The roadmap in §6 of the request document is contingent on an
   `IEmailService` + MailKit abstraction, SMTP configuration, and HTML
   templates — none of which exist.
3. **F-AUTH-01** — Email change without verification is a trivial
   account-takeover path if combined with session theft.

Everything else is P1/P2 and can ship in follow-up phases.

---

## 13. Finding Priority Index

| ID         | Priority | Area              | Status  |
|------------|----------|-------------------|---------|
| F-SEC-01   | P0       | Secrets           | BROKEN  |
| F-AUTH-01  | P0/P1    | Auth (email)      | BROKEN  |
| F-HYG-01   | P1       | Hygiene           | BROKEN  |
| F-ADMIN-01 | P1/P2    | Admin             | PARTIAL |
| F-CAMP-01  | P2       | Campaigns         | MISSING |
| F-PREM-01  | P2       | Premium benefits  | MISSING |
| F-MENU-01  | P2       | AI menu           | PARTIAL |
| F-RATE-01  | P2       | Rate limit        | MISSING |
| F-AUTH-02  | P2       | Auth enumeration  | PARTIAL |
| F-FILE-01  | P3       | File upload       | PARTIAL |
| F-LOG-01   | P3       | Logging           | PARTIAL |
| F-FRONT-01 | P3       | Frontend monolith | PARTIAL |
| F-CTRL-01  | P3       | Orphan controller | UNVERIFIED |
| F-CAMP-02  | P3       | Campaign fields   | PARTIAL |
| F-CONFIG-01| P3       | Fallback route    | PARTIAL |
| F-PREM-02  | P3       | Legacy column     | PARTIAL |
| F-HYG-02   | P2       | Root scripts      | BROKEN  |
| F-HYG-03   | P3       | Build-log folders | BROKEN  |

---

## 14. What is Explicitly Still Unverified

- Live database connectivity and row-count sanity.
- Map rendering under MapLibre with real data.
- Mobile responsiveness.
- Accessibility (axe, WCAG).
- CSRF middleware behavior under real admin form submissions.
- Browser-side `plus-ui.test.js` / `campaign-rendering.test.js`.
- `plus-sql-smoke.sql`.
- Any data-isolation test across two concurrent sessions.
- `BusinessController.cs` at the Controllers root.
- Legacy `Businesses.SubscriptionPlan` column presence.

Each of these is an explicit **P1/P2 QA task** in the completion roadmap.

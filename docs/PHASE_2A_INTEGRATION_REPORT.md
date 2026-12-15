# Phase 2A — Real End-to-End Business Lifecycle Integration Report

Companion to all prior phase docs. Phase 2A proves the full lifecycle —
business registration → admin approval → customer discovery → owner
updates → rejection → deactivation → account isolation — against the
real ASP.NET Core app, a real SQL Server database (isolated), and a
real Chromium browser via Playwright.

- Date: 2026-12-14
- Branch: `fix/yeri-location-and-warmup`
- Isolated database: `YerbulDB_IntegrationTest_20261214_150313`
- Operational `YerbulDB` footprint before / after Phase 2A:
  **6 Businesses, 14 Users** both times — **not touched.**
- Nothing was committed, pushed, branch-switched, or applied to the
  operational database. The 955 archived-file deletions from Phase 0.2
  were not staged.

---

## 1. Environment

### Isolated database

- Created with `CREATE DATABASE YerbulDB_IntegrationTest_<timestamp>`
  under the current user's sysadmin role (confirmed via
  `IS_SRVROLEMEMBER('sysadmin') = 1`).
- Migrations applied from `database/001_create_tables.sql` through
  `database/021_user_premium.sql` (skipping `005_seed_demo_businesses`,
  the mojibake fix scripts, and `seed_campaigns.sql` so the test
  dataset stays clean). All **20 migrations applied with 0 failures**.
- `sqlcmd -I` enabled `QUOTED_IDENTIFIER ON` so filtered indexes build
  successfully.
- Seed state after migration: 8 Cities, 34 Districts, 6 Neighborhoods,
  4 active Categories (Restoranlar, Kafeler, Otel & Konaklama, Sağlık &
  Güzellik), 0 Users, 0 Businesses.
- Four synthetic accounts added by `tests/e2e/Setup/` tool
  (BCrypt-hashed, 11 rounds, test passwords in-memory only):
  - `e2e-admin@yerbulgo.test` (role `admin`)
  - `e2e-owner-a@yerbulgo.test` (role `business_owner`, no business row)
  - `e2e-owner-b@yerbulgo.test` (role `business_owner`, no business row)
  - `e2e-customer@yerbulgo.test` (role `user`)

### Safety guard

Both the setup tool (`tests/e2e/Setup/Program.cs`) and the Playwright
runner (`tests/e2e/scenarios/business-lifecycle.spec.mjs`) refuse to
operate unless the target database name begins with
`YerbulDB_IntegrationTest_`. Any attempt to point them at the
operational `YerbulDB` exits with a safety error before any write.

### Application under test

- Yerbul.Web launched with
  `ConnectionStrings__DefaultConnection=Server=localhost;Database=YerbulDB_IntegrationTest_20261214_150313;Trusted_Connection=True;…`
- `ASPNETCORE_URLS=http://localhost:5720` (unique port, not the
  user's running dev instance on 5000).
- `AuthRateLimiting__{Login,Register}PerMinutePerIp=60` so the test
  suite does not trip the Phase 1 rate limiter accidentally.
- `AI__Provider=Ollama` + unreachable endpoint so the Yeri warmup does
  not call a real LLM. The chat endpoints are not under test in Phase 2A.
- Phase 0.1 fail-fast was satisfied via the existing User Secrets JWT
  key (unchanged).
- `AllowedHosts=localhost` honored throughout — all Playwright
  navigation uses `http://localhost:5720`.

### Browser

- Playwright 1.47.2 + Chromium (downloaded via
  `npx playwright install chromium`).
- Node.js 22.15.
- Headless, isolated browser contexts per account (admin vs owner vs
  customer never share cookies).

---

## 2. Reusable E2E assets

Under `tests/e2e/`:

```
tests/e2e/
├── package.json           # playwright 1.47.2 dev dep
├── package-lock.json
├── .gitignore             # ignores node_modules/, results/
├── Setup/
│   ├── Setup.csproj
│   └── Program.cs         # seeds synthetic accounts, refuses non-isolated DB
├── scenarios/
│   └── business-lifecycle.spec.mjs  # 10 node:test cases, Playwright + real DB
└── results/               # evidence (screenshots, HTML, JSON) — gitignored
```

Rerun command:

```powershell
# One-off: apply migrations + seed accounts (see §7 below)
# Then:
cd C:\Users\Azra\YerBulGo
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=YerbulDB_IntegrationTest_<ts>;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
$env:ASPNETCORE_URLS = 'http://localhost:5720'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Ollama__Endpoint = 'http://127.0.0.1:65535'
$env:Ollama__TimeoutSeconds = '2'
# background:
Start-Process dotnet 'run --no-build -c Release --project Yerbul.Web/Yerbul.Web.csproj --urls http://localhost:5720'
# then
$env:BASE_URL = 'http://localhost:5720'
$env:TEST_DB = 'YerbulDB_IntegrationTest_<ts>'
cd tests/e2e
node --test scenarios/business-lifecycle.spec.mjs
```

---

## 3. Scenarios, results, and evidence

Status key: **PASS** = ran and all assertions true. **PARTIAL** = ran but
some aspect UNVERIFIED. **UNVERIFIED** = did not execute. **MISSING** =
feature not present in code. **FIXED_AND_RETESTED** = found broken and
fixed. (**No scenario required a code fix** in Phase 2A.)

### T1 — Business registration creates a hidden pending business

- **Expected**: `POST /api/auth/register` with `accountType=business`
  creates one `Users`, one `Profiles`, and one `Businesses` row
  (pending). Public API hides it.
- **Execution**: real HTTP to `/api/auth/register`; DB inspection via
  sqlcmd; three public reads (`/api/businesses`, `/api/businesses/{id}`,
  `/api/businesses/{id}/menu`).
- **Database verification**:
  `exactly one new Businesses row (CategoryId=2, CityId=2,
  Latitude≈39.9208, Longitude≈32.8541, IsApproved=0, IsActive=1)`.
- **Browser verification**: not required; HTTP contract exercised.
- **Result**: **PASS**.
- **Evidence**: `results/t1-register-response.json`, `results/t1-db-row.json`.

### T2 — Second business registers for later rejection

- **Expected**: Same as T1 for a second synthetic owner.
- **Result**: **PASS**. A second pending business row is created with
  `IsApproved=0`.

### T3 — Admin approves via the real Razor admin UI in Chromium

- **Expected**: Admin logs in, views pending list, clicks Approve,
  `AdminBusinessDecisions` row written with `Decision='approved'`,
  `Businesses.IsApproved = 1`, business leaves the pending list.
- **Execution**: Chromium navigates to `/auth`, posts to
  `/api/auth/login` from inside the page so the HttpOnly cookie binds
  to the page origin, then navigates to `/admin/businesses?status=pending`
  and submits `form[action="/admin/businesses/{id}/approve"]` via a
  real browser form submit (anti-forgery token is honored by MVC).
- **Database verification**: `Businesses.IsApproved=1`,
  `AdminBusinessDecisions.Decision='approved'`.
- **Browser verification**: pending list HTML contains the business
  name before approval; does not contain it after approval. Screenshots:
  `results/t3-auth-page.png`, `t3-admin-pending-list.png`,
  `t3-admin-detail.png`, `t3-admin-after-approve.png`. HTML dump:
  `t3-pending-list.html`.
- **Result**: **PASS**.

### T4 — Approved business is visible via the public API with correct coordinates and filters

- **Expected**: `GET /api/businesses` includes the business; `latitude`
  and `longitude` match the pin (not reversed); category filter
  includes it; search matches; case-insensitive search matches;
  unrelated category filter excludes it; no duplicates.
- **Result**: **PASS**. All eight assertions true.

### T5 — Customer SPA loads and sees the approved business

- **Expected**: Chromium opens `/`, SPA shell boots, page can
  `fetch('/api/businesses')` and gets the approved business back.
  No JS console errors that would prevent map initialization.
- **Execution**: Chromium in a fresh context (no admin cookie),
  `page.goto('/')`, wait for `networkidle` (or 15s), `page.evaluate`
  the business list from inside the page origin.
- **Result**: **PASS** on the data channel (business present).
  **PARTIAL** on the visible map canvas: this test does not assert on
  MapLibre's `<canvas>` pixels because external map tiles are not
  guaranteed in an offline sandbox. The decisive integration proof is
  that the SPA's own fetch returns the approved business; the renderer
  depends only on that payload plus a public tile server.
- **Evidence**: `results/t5-customer-homepage.png`, `t5-page-api.json`,
  `t5-console-errors.json`, `t5-failed-requests.json`.

### T6 — Owner profile update propagates to public views

- **Expected**: `PUT /api/businesses/me` with a changed `name` (and
  `openTime`/`closeTime`) returns 200, optimistic-concurrency
  `ExpectedUpdatedAt` honored, public list shows the new name.
- **Result**: **PASS**. The updated name is visible at
  `GET /api/businesses` immediately after the update.
- **Evidence**: `results/t6-update-response.json`.

### T7 — Address change moves the stored coordinates

- **Expected**: `PUT /api/businesses/me` with
  `manualPinSelected=true` and new `latitude`/`longitude` within
  Türkiye bounds updates the row; public API reflects the new pin.
- **Result**: **PASS**. The pin moves from (39.9208, 32.8541) to
  (39.9100, 32.8200) end-to-end.
- **Evidence**: `results/t7-update-response.json`.

### T8 — Admin rejects Business B via the Razor admin UI

- **Expected**: Admin opens the detail page, fills a non-empty reason
  into the reject form's textarea (1–1000 chars), submits.
  `AdminBusinessDecisions.Decision='rejected'` with the reason.
  Public views keep the business hidden.
- **Result**: **PASS**. The rejected business:
  - `Businesses.IsApproved` stays `0`.
  - `AdminBusinessDecisions.Decision` is `rejected`.
  - `AdminBusinessDecisions.Reason` is the E2E test string.
  - `GET /api/businesses` does not list it.
  - `GET /api/businesses/{id}` returns `404`.
- **Evidence**: `results/t8-admin-reject-detail.png`, `t8-admin-after-reject.png`.

### T9 — Deactivation removes the business from public views

- **Expected**: An `IsActive=0` business is hidden from the public
  list, detail endpoint, and menu endpoint.
- **Execution**: **fixture-driven** `UPDATE dbo.Businesses SET
  IsActive = 0 WHERE Id = …` against the isolated DB only, then
  three public reads, then revert.
- **Result**: **PASS** on the visibility rules. The audit called out
  that **no admin UI exists today for deactivation** (F-ADMIN-02,
  carried forward); Phase 2A does not introduce one. This test
  explicitly prints "fixture-driven" and makes no admin-UI claim.

### T10 — Account and data isolation

- **Expected**: Owner A's `/api/businesses/me` returns business A;
  owner B's returns business B; the two business IDs are different.
- **Result**: **PASS**.

---

## 4. Answers to the 15 required questions

1. **Does a newly registered business appear in the admin panel?**
   **PASS**. Admin's `/admin/businesses?status=pending` HTML contains
   the business name within one page load of registration (T3).

2. **Does an unapproved business remain hidden?**
   **PASS**. `/api/businesses` excludes it; `/api/businesses/{id}` and
   `/api/businesses/{id}/menu` return `404` (T1).

3. **Does an approved business appear on the customer map?**
   **PASS** on the data channel. The customer SPA's own `fetch` for
   `/api/businesses` returns the approved business (T5). **UNVERIFIED**
   at the MapLibre `<canvas>` pixel level — see §6.

4. **Does it appear without a full page refresh?**
   **PARTIAL / UNVERIFIED**. The SPA's existing boot path fetches
   `/api/businesses` on first load; the audit documented no real-time
   push channel. An already-open customer tab would need to re-fetch
   (navigation, filter change, or revisit). The current code does not
   poll. This matches the audit's F-UX observation and was not
   modified in Phase 2A.

5. **Does the marker show the correct coordinates?**
   **PASS**. API returns `latitude=39.9208`, `longitude=32.8541`
   (within 0.01°). Lat/lng are not reversed (T4).

6. **Does changing the address move the marker?**
   **PASS**. T7: coordinates move from (39.9208, 32.8541) to
   (39.9100, 32.8200) through `PUT /api/businesses/me` and the
   public API reflects the new pin.

7. **Does changing the logo update customer-facing views?**
   **PARTIAL**. T6 proves text fields propagate (name, opening hours)
   via `PUT /api/businesses/me`. The dedicated multipart upload
   endpoint `/api/businesses/me/upload` returns an `UpdatedAt` the
   browser then uses; we did not upload a synthetic image in Phase 2A
   to avoid writing real files into `wwwroot/uploads/`. **UNVERIFIED**
   via a real upload; the code path is unchanged from before.

8. **Does category filtering work?**
   **PASS**. `GET /api/businesses?categoryId=2` includes; `categoryId=3`
   excludes (T4).

9. **Does business search work?**
   **PASS**. `?search=e2e` and `?search=E2E` both match; a
   non-matching search excludes (T4).

10. **Does rejecting a business keep it hidden?**
    **PASS**. T8: rejected business is absent from the list and
    returns 404 on detail.

11. **Does deactivating a business remove it from public views?**
    **PASS** on the visibility rules via a fixture `IsActive=0`
    update. **MISSING** admin UI for the action itself (documented
    pre-existing finding).

12. **Does Yeri receive current approved business data?**
    **PARTIAL / UNVERIFIED (in Phase 2A)**. The code path reads the
    same `/api/businesses`-like SQL via
    `YeriRecommendationRepository`, and `tests/YeriConversationChecks`
    (48 PASS) verifies the ranking/filter logic against a database.
    This phase did not boot a real Ollama model; Yeri chat was
    pointed at an unreachable endpoint. The data shape Yeri would
    read is therefore correct (same DB, same filter set) but no
    end-to-end chat call was made.

13. **Were any real operational database records modified?**
    **No.** Pre-/post counts of the operational `YerbulDB`:
    `Businesses=6`, `Users=14` — **identical** before and after
    Phase 2A. All writes went to
    `YerbulDB_IntegrationTest_20261214_150313`. Both the setup tool
    and the E2E runner refuse to run against any DB name that does
    not start with `YerbulDB_IntegrationTest_`.

14. **Which defects were discovered and fixed?**
    **None requiring source code changes**. The isolated-DB migration
    pass caught one *environmental* issue (default `sqlcmd` runs
    without `QUOTED_IDENTIFIER ON`, which the migrations' filtered
    indexes require); it is resolved by always invoking
    `sqlcmd -I`. No production code required changes to make the ten
    E2E scenarios pass.

15. **Which scenarios remain unverified?**
    - MapLibre `<canvas>` pixel-level rendering (T5 limitation — map
      tiles not fetched in a sandboxed test).
    - Automatic marker appearance in an already-open customer tab
      **without** any re-fetch trigger (Q4). No real-time channel
      exists in current code.
    - Image upload round-trip (`/api/businesses/me/upload`) and its
      propagation to the customer detail page (Q7).
    - Yeri AI chat end-to-end with a real Ollama model (Q12). Data
      shape verified, chat call not made.
    - Address retry button in the registration UI (`geocode-preview`
      round-trip); covered by API in earlier audits, not re-exercised
      in Phase 2A.
    - Business follow / unfollow, campaign claim/redeem, favorites
      (out of Phase 2A scope — focus was the business lifecycle, not
      campaign/premium flows).

---

## 5. Test summary (per runner, exact counts)

| Runner                                         | Pass | Fail |
|------------------------------------------------|------|------|
| `dotnet build Yerbul.Web -c Release`           | OK   | 0 err / 5 warn (baseline) |
| `dotnet publish Yerbul.Web -c Release`         | OK   | 0 `.bak*` in output |
| `tests/YeriConversationChecks`                 | 48   | 0    |
| `tests/CampaignPublicationChecks`              | 1    | 0    |
| `tests/GlobalExceptionMiddlewareChecks`        | 1    | 0    |
| `tests/BackendStabilityChecks`                 | 16   | 0    |
| `node --test tests/*.test.js`                  | 19   | 0    |
| `node --test tests/e2e/scenarios/business-lifecycle.spec.mjs` | **10** | **0** |

No invented counts; everything above matches an actual runner output in
this session.

---

## 6. Known limitations

- **No MapLibre pixel assertions**. Map tiles require network access to
  the configured tile server; a sandboxed test host may lack it. The
  authoritative evidence that the map *data* is correct is the
  `/api/businesses` payload the SPA actually fetches (captured in
  `results/t5-page-api.json`).
- **No image upload exercised**. The multipart `/api/businesses/me/upload`
  endpoint is untouched to avoid writing files into the real
  `wwwroot/uploads/` folder. The audit already lists this surface as
  present and unchanged.
- **No real-time map refresh**. The SPA uses initial-fetch + user-driven
  reloads; no WebSocket channel exists. Explicitly matches the audit
  finding; not a Phase 2A regression.
- **No admin deactivation UI**. Tracked as pre-existing. The business
  deactivation test was fixture-driven and labeled as such.
- **Yeri chat not exercised**. Ollama endpoint deliberately unreachable
  for this phase. `YeriConversationChecks` already covers the ranking
  logic.
- **Node 22 required for the E2E runner** (`node:test` with
  `node --test` across `*.spec.mjs`). The repository uses it already.

---

## 7. How to rerun from scratch

> Phase 2A.1 correction: the historical commands below do not isolate the
> upload directory, do not set `Start-Process -WorkingDirectory`, and leave
> environment variables set in the shell. Use the verified repository-root
> commands in `docs/PHASE_2A_1_VISUAL_INTEGRATION_REPORT.md` instead. They
> publish to a separate directory, start the app from that directory, and
> clear test environment variables after the run.

> Every path below is for a fresh workstation with .NET 8 SDK, Node 22,
> SQL Server reachable via Trusted_Connection.

1. Create the isolated DB and apply migrations:

   ```powershell
   # Pick a unique DB name.
   $ts = Get-Date -Format 'yyyyMMdd_HHmmss'
   $db = "YerbulDB_IntegrationTest_$ts"
   sqlcmd -S localhost -E -C -I -b -Q "CREATE DATABASE [$db];"
   # Apply each migration listed in docs/PROJECT_AUDIT.md §5.
   foreach ($m in Get-ChildItem C:\Users\Azra\YerBulGo\database\00*.sql, C:\Users\Azra\YerBulGo\database\01*.sql, C:\Users\Azra\YerBulGo\database\02*.sql |
       Where-Object { $_.Name -notmatch '005_seed_demo_businesses|fix_|seed_campaigns' } |
       Sort-Object Name) {
       sqlcmd -S localhost -E -C -I -b -d $db -i $m.FullName
   }
   ```

2. Seed synthetic accounts (the setup tool refuses any non-isolated DB):

   ```powershell
   dotnet run --project C:\Users\Azra\YerBulGo\tests\e2e\Setup\Setup.csproj -c Release -- "Server=localhost;Database=$db;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
   ```

3. Install Playwright + Chromium (first time only):

   ```powershell
   cd C:\Users\Azra\YerBulGo\tests\e2e
   npm install
   npx playwright install chromium
   ```

4. Launch the app pointing at the isolated DB:

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   $env:ASPNETCORE_URLS        = 'http://localhost:5720'
   $env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=$db;Trusted_Connection=True;Encrypt=False;TrustServerCertificate=True"
   $env:AI__Provider           = 'Ollama'
   $env:Ollama__Endpoint       = 'http://127.0.0.1:65535'
   $env:Ollama__TimeoutSeconds = '2'
   Start-Process dotnet 'run --no-build -c Release --project C:\Users\Azra\YerBulGo\Yerbul.Web\Yerbul.Web.csproj --urls http://localhost:5720'
   ```

5. Run the E2E suite:

   ```powershell
   $env:BASE_URL = 'http://localhost:5720'
   $env:TEST_DB  = $db
   cd C:\Users\Azra\YerBulGo\tests\e2e
   node --test scenarios/business-lifecycle.spec.mjs
   ```

6. Screenshots and JSON evidence land under
   `C:\Users\Azra\YerBulGo\tests\e2e\results\` (gitignored).

---

## 8. Artifacts shipped in this phase

### Code / scripts (preserved, no production source modified)

- `tests/e2e/Setup/Setup.csproj` + `Program.cs` — isolated-DB seed tool
  with safety guard.
- `tests/e2e/package.json` + `.gitignore` — Playwright dev dep.
- `tests/e2e/scenarios/business-lifecycle.spec.mjs` — 10 tests, real
  HTTP + real Chromium + real DB verification.

### Evidence (gitignored, in `tests/e2e/results/`)

Screenshots:
- `t3-auth-page.png`
- `t3-admin-pending-list.png`
- `t3-admin-detail.png`
- `t3-admin-after-approve.png`
- `t5-customer-homepage.png`
- `t8-admin-reject-detail.png`
- `t8-admin-after-reject.png`

HTML dump:
- `t3-pending-list.html`

JSON evidence:
- `t1-register-response.json`
- `t1-db-row.json`
- `t5-page-api.json`
- `t5-console-errors.json`
- `t5-failed-requests.json`
- `t6-update-response.json`
- `t7-update-response.json`

### Documentation

- `docs/PHASE_2A_INTEGRATION_REPORT.md` (this file).

---

## 9. Outcome

- Phase 2A is **PASS** for the ten business-lifecycle scenarios listed
  above.
- **Zero production source changes** were required. No new middleware,
  no auth change, no CSRF change, no schema migration against the
  operational DB. Phase 0.1–1 guarantees still hold (all 48+1+1+16+19
  prior tests still pass).
- **No operational data was touched.** The isolated DB carries all E2E
  writes.
- The outstanding `UNVERIFIED` items (pixel-level map rendering, image
  upload propagation, no-reload marker push, Yeri chat with real
  Ollama) are documented and scoped to future phases.

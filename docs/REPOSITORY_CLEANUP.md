# Repository Cleanup — Phase 0.2

Companion to [`PROJECT_AUDIT.md`](./PROJECT_AUDIT.md),
[`COMPLETION_ROADMAP.md`](./COMPLETION_ROADMAP.md) and
[`SECURE_CONFIGURATION.md`](./SECURE_CONFIGURATION.md). Phase 0.2 moves
obsolete development artifacts out of the active repository into a
timestamped archive outside the Git working tree. **Nothing was
permanently deleted and no commit was made.**

- Phase: 0.2 — Safe Repository Cleanup and Organization
- Date: 2026-12-14
- Branch: `fix/yeri-location-and-warmup`
- HEAD at start: `239b950`
- Operator: cleanup performed by the assistant; no external services
  were called; no database row was touched.

---

## 1. Initial repository inventory

Snapshot collected before any file was moved:

| Category                                                           | Count       |
|--------------------------------------------------------------------|-------------|
| `.bak*` / `.backup*` files (excluding `/.git/`, `bin/`, `obj/`)    | 204         |
| Of those, **tracked in git**                                       | 203         |
| `.build_*/` directories at repo root                               | 12 dirs     |
| `.stage*` entries at repo root                                     | 1 dir + 1 file (`.stage4_build_output/`, `.stage2_user_ui.tsv.bak_i18n_stage2_resume_20261014`) |
| `__pycache__/` directory                                           | 1           |
| Repo-root Python helper scripts                                    | 44          |
| Repo-root `*.patch` files                                          | 5           |
| Repo-root text artifacts (`replaces.txt`, `all_edits.txt`, …)      | 4           |
| Repo-root one-off JS files (`recovered_app.js`, `scratch_menu.js`, `test_api.js`, `update_profile.js`) | 4 |
| `fix_encoding.sql` at repo root (duplicate of `database/fix_encoding.sql`) | 1 |

A total of **1 029 physical files** matched the archive criteria and
were moved (see §3).

---

## 2. File classifications

Classification is based on **actual file contents and references**, not
filename alone. Files protected by this classification were **not**
moved.

| Classification              | Example paths                                                                 | Action |
|-----------------------------|--------------------------------------------------------------------------------|--------|
| **ACTIVE_SOURCE**           | `Yerbul.{Web,Application,Domain,Infrastructure}/**/*.{cs,cshtml}` (excluding `.bak`); `tools/**/*.cs`, `tools/**/*.csproj` | preserved |
| **REQUIRED_CONFIGURATION**  | `*.csproj`, `Yerbul.Web/Properties/launchSettings.json`, `appsettings.example.json`, `.gitignore`, `appsettings.json` (local, gitignored) | preserved |
| **REQUIRED_MIGRATION**      | `database/001_…sql` through `database/021_…sql`, `database/seed_campaigns.sql`, `database/fix_categories.sql`, `database/fix_encoding.sql`, `database/fix_mojibake.sql` | preserved |
| **REQUIRED_TEST**           | `tests/{YeriConversationChecks, CampaignPublicationChecks, GlobalExceptionMiddlewareChecks}/**`, `tests/*.test.js`, `tests/plus-sql-smoke.sql`, `tests/yeri-ranking.md` | preserved |
| **USEFUL_DEVELOPMENT_TOOL** | `tools/BackfillBusinessCoordinates/`, `tools/ProvisionAdmin/`, `tools/YeriScoringSimulation/` (source only; their `bin/` outputs left alone) | preserved |
| **SAFE_TO_ARCHIVE**         | Every `.bak_*` / `.backup_*` under `Yerbul.*`, `database/`, `tests/`, `tools/`, repo root (except two sensitive appsettings backups); `.build_*/`, `.stage4_build_output/`, `.stage2_user_ui.tsv.bak_…`; `__pycache__/`; repo-root `recovered_*.py`, `apply_*.py`, `extract_*.py`, `fix_*.py`, `patch_*.py`, `reconstruct*.py`, `replay_*.py`, `peek.py`, `get_all.py`, `modify.py`, `filter*.py`, `add_*.py`, `recover_*.py`, `update_markers.py`; repo-root `*.patch`, `all_edits.txt`, `business_profile_block.txt`, `replaces.{txt,json}`, `recovered_app.js`, `scratch_menu.js`, `test_api.js`, `update_profile.js`; root-level duplicate `fix_encoding.sql` | archived |
| **REQUIRES_MANUAL_REVIEW**  | `Yerbul.Web/appsettings.json.bak_20261017_yeri_route_distance` and `Yerbul.Web/appsettings.json.bak_stage1_ollama_20261014` — these snapshots contain Phase-0.1 era plaintext secrets and must not be copied into an unprotected archive; `tools/*/bin/` — tracked build outputs for one-off migration tools that may still be useful and were not part of the Phase 0.2 scope | left in place |

The two `appsettings.json.bak_*` files were detected by a filename scan
only. Their contents were not displayed. Their disposition decision is
the owner's.

---

## 3. Archive location and content

- **Archive root**: `C:\Users\Azra\YerBulGo_Archives\Phase_0_2_20261214_143557`
- **Manifest**: `C:\Users\Azra\YerBulGo_Archives\Phase_0_2_20261214_143557\MANIFEST.tsv`
- **Files archived**: **1 029**
- **Manifest rows (excluding header)**: **1 029**
- **Hash verification**: SHA-256 before and after move, 0 mismatches
- **Total archived bytes**: **220 655 078** (~210 MiB; dominated by
  `.build_*/` DLLs copied in each historical build)
- **Protocol**: each file was `Move-Item`'d (not copied) to the archive,
  preserving its original relative path under the new root
- **Overwrite behaviour**: existing paths in the archive would be
  skipped; none occurred

The manifest is a UTF-8 TSV with a one-line header:

```
original_relative_path	size_bytes	sha256	moved_at_utc
```

Every row records one archived file and is enough to rebuild its path,
validate its hash, and restore it.

---

## 4. Preserved files

Phase 0.1 and prior work is intact:

- `Yerbul.Web/Program.cs` — unchanged after Phase 0.1 fail-fast changes.
- `Yerbul.Web/appsettings.json` — stays scrubbed; still gitignored.
- `Yerbul.Web/Properties/launchSettings.json` — present, tracked,
  Development profile loaded.
- All newly-added (`??`) controllers / views / JS / CSS / SVG for
  Business Plus, User Premium, Saved Routes, Business Features,
  Favorites: untouched.
- All 27 pre-existing modified files on the branch: untouched.
- All 25 `database/*.sql` migrations: untouched.
- `docs/PROJECT_AUDIT.md`, `docs/COMPLETION_ROADMAP.md`,
  `docs/SECURE_CONFIGURATION.md`: untouched.
- All `tests/` projects and `tests/*.test.js`, `tests/plus-sql-smoke.sql`,
  `tests/yeri-ranking.md`: untouched.
- User Secrets store (`JwtSettings:Secret`): present, unchanged.

---

## 5. Files requiring manual review

| Path (relative to repo)                                             | Reason                                | Recommended action |
|---------------------------------------------------------------------|---------------------------------------|--------------------|
| `Yerbul.Web/appsettings.json.bak_20261017_yeri_route_distance`      | May contain a previously committed JWT secret and Gemini key. | Open locally, confirm contents, then either securely destroy (`Remove-Item` + `sdelete`-style) or archive into a protected store outside this repo. Treat any secret inside as compromised and rotate it per `SECURE_CONFIGURATION.md §5 / §6`. |
| `Yerbul.Web/appsettings.json.bak_stage1_ollama_20261014`            | Same as above.                        | Same as above. |
| `tools/BackfillBusinessCoordinates/bin/**`, `tools/ProvisionAdmin/bin/**`, `tools/YeriScoringSimulation/bin/**` | Tracked build outputs. Not in Phase 0.2 scope. | Decide whether the one-off tools should be re-publishable from source. If yes, remove their `bin/` from the git index on a dedicated commit so `**/[Bb]in/` in `.gitignore` can take over. |

---

## 6. Updated `.gitignore` rules

The following new patterns are now in effect (see the file for the
exact block, around lines 26–96):

```
*.bak_*
*.backup
*.backup_*
*.orig
*.rej
*.swo

__pycache__/
*.pyc
*.pyo
.pytest_cache/
.mypy_cache/
.ruff_cache/

/.build_*/
/.stage*
/.archive/
/YerBulGo_Archives/

/*.patch
```

Plus explicit, **narrow** path ignores for every repo-root helper
script and one-off artifact archived in §3 (e.g. `/recovered_app.js`,
`/scratch_menu.js`, `/fix_encoding.sql`). Narrow paths were chosen
deliberately so a legitimate future `tools/**/*.py` file does not get
silently hidden.

Pattern checks against synthetic paths (`git check-ignore -v --no-index`):

| Candidate path                                   | Result |
|--------------------------------------------------|--------|
| `all_edits.txt`                                  | ignored by `/all_edits.txt` |
| `scratch_menu.js`                                | ignored by `/scratch_menu.js` |
| `diff.patch`                                     | ignored by `/*.patch` |
| `something.bak`                                  | ignored by `*.bak` |
| `foo.bak_x`                                      | ignored by `*.bak_*` |
| `.build_xyz/file.txt`                            | ignored by `/.build_*/` |
| `__pycache__/x.pyc`                              | ignored by `__pycache__/` |
| `recovered_script_99.py`                         | ignored by `recovered_script_*.py` |
| `Yerbul.Web/Properties/launchSettings.json`      | **NOT ignored** (correct) |
| `docs/PROJECT_AUDIT.md`                          | **NOT ignored** (correct) |
| `database/001_create_tables.sql`                 | **NOT ignored** (correct) |
| `tests/YeriConversationChecks/Program.cs`        | **NOT ignored** (correct) |

No `git add`, `git rm`, or other staging operations were performed.

---

## 7. `Yerbul.Web.csproj` publish hardening

Added an item-group that removes `.bak*` / `.backup*` from `Content`,
`None`, `Compile`, `EmbeddedResource`, and `StaticWebAsset`, plus an
explicit removal of `appsettings*.bak*` / `appsettings*.backup*` from
`Content` and `None`. Without this, the SDK.Web `StaticWebAssets`
pipeline picks up `wwwroot/**/*.bak_*` as servable assets and fails the
publish with `MSB3030` when the backups are not on disk (confirmed once
on the first publish attempt, then resolved).

---

## 8. Publish validation results

- `dotnet publish Yerbul.Web/Yerbul.Web.csproj -c Release -o <scratch>`
  → **succeeded**.
- `find <publish> -name "*.bak*" -o -name "*.backup*"` → **0 matches**.
- Required frontend assets in publish output (all present):

  | Path                                   | Present |
  |----------------------------------------|---------|
  | `wwwroot/index.html`                   | ✅ |
  | `wwwroot/profile.html`                 | ✅ |
  | `wwwroot/business-detail.html`         | ✅ |
  | `wwwroot/ai-chat.html`                 | ✅ |
  | `wwwroot/js/app.js`                    | ✅ |
  | `wwwroot/js/admin-app.js`              | ✅ |
  | `wwwroot/js/favorites.js`              | ✅ |
  | `wwwroot/js/saved-routes.js`           | ✅ |
  | `wwwroot/js/business-plus.js`          | ✅ |
  | `wwwroot/js/business-features.js`      | ✅ |
  | `wwwroot/js/i18n.js`                   | ✅ |
  | `wwwroot/css/style.css`                | ✅ |
  | `wwwroot/i18n/{tr,en,ar}.json`         | ✅ (all three) |
  | `wwwroot/yeri.glb` (mascot model)      | ✅ |
  | `wwwroot/assets/*.svg`, `*.png`        | ✅ |

The publish target was `%TEMP%/claude/s/<session>/scratchpad/publish`
and is **not** a deployment surface.

---

## 9. Build and test results

Baseline (pre-cleanup): `dotnet build -c Release` → 0 errors, 5
warnings.

Post-cleanup:

- `dotnet build Yerbul.Web/Yerbul.Web.csproj -c Release` → **0 errors,
  5 warnings** (same baseline).
- `dotnet build tests/YeriConversationChecks/*.csproj -c Release` →
  0 errors.
- `dotnet build tests/CampaignPublicationChecks/*.csproj -c Release` →
  0 errors.
- `dotnet build tests/GlobalExceptionMiddlewareChecks/*.csproj -c Release` →
  0 errors.
- `dotnet run tests/YeriConversationChecks` → **48 PASS** / 0 FAIL.
- `dotnet run tests/CampaignPublicationChecks` →
  `Campaign publication checks passed.`
- `dotnet run tests/GlobalExceptionMiddlewareChecks` →
  `GlobalExceptionMiddleware checks passed.`
- `node --test tests/*.test.js` (Node 22.15) →
  **19 tests pass**, 0 fail, 0 skipped (`campaign-rendering.test.js`,
  `legacy-saved-import.test.js`, `plus-ui.test.js`,
  `yeri-scoring-rendering.test.js`).

Application startup (fresh PowerShell session, no manual env vars,
`dotnet run --project Yerbul.Web --urls http://127.0.0.1:5680`):

```
Hosting environment: Development
Now listening on: http://127.0.0.1:5680
Application started. Press Ctrl+C to shut down.
```

User Secrets loaded (`JwtSettings:Secret` present, Phase 0.1 fail-fast
not triggered). The pre-existing `AntiCsrfMiddleware` blocks unheadered
HTTP probes with `400`, which is unchanged pre-/post-cleanup and not a
regression.

---

## 10. Reversibility — exact restoration instructions

Every archived file remains on disk at
`C:\Users\Azra\YerBulGo_Archives\Phase_0_2_20261214_143557` with its
original relative path preserved. Nothing was deleted. Three restoration
modes:

### 10.1 Restore one file

```powershell
$archive = 'C:\Users\Azra\YerBulGo_Archives\Phase_0_2_20261214_143557'
$relative = 'Yerbul.Web\Controllers\AuthController.cs.bak_jwt_fix'  # from the manifest
Move-Item -LiteralPath (Join-Path $archive $relative) -Destination (Join-Path 'C:\Users\Azra\YerBulGo' $relative)
```

### 10.2 Restore everything

```powershell
$archive = 'C:\Users\Azra\YerBulGo_Archives\Phase_0_2_20261214_143557'
$repo    = 'C:\Users\Azra\YerBulGo'
Import-Csv -Path (Join-Path $archive 'MANIFEST.tsv') -Delimiter "`t" | ForEach-Object {
    $src = Join-Path $archive $_.original_relative_path
    $dst = Join-Path $repo    $_.original_relative_path
    New-Item -ItemType Directory -Path (Split-Path $dst -Parent) -Force | Out-Null
    Move-Item -LiteralPath $src -Destination $dst
}
```

### 10.3 Restore from the git index (for tracked archived files)

For any file that is `D` in `git status` (i.e. was tracked before being
archived), running `git checkout -- <path>` restores it from the index
with no network or archive access required.

### 10.4 Verify the archive hashes anytime

```powershell
$archive = 'C:\Users\Azra\YerBulGo_Archives\Phase_0_2_20261214_143557'
Import-Csv -Path (Join-Path $archive 'MANIFEST.tsv') -Delimiter "`t" | ForEach-Object {
    $file = Join-Path $archive $_.original_relative_path
    $got  = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
    if ($got -ne $_.sha256) { "MISMATCH $($_.original_relative_path)" }
}
```

Expected output: nothing (silent success).

---

## 11. What was explicitly **not** done

- No `git reset`, `git clean`, `git stash`.
- No `git add`, `git rm`, `git commit`, `git push`.
- No branch switch, no history rewrite, no force-push.
- No database change, no migration execution, no row mutation.
- No change to UI, controllers, services, or business logic.
- No regeneration of any secret; `JwtSettings:Secret` in User Secrets
  is the same value as it was at the end of Phase 0.1.
- The user's running process (`Yerbul.Web.exe` started by the user, not
  by this session) was left running.
- The two sensitive `appsettings.json.bak_*` snapshots were **not**
  copied to the archive or anywhere else.

---

## 12. Known limitations and follow-ups for later phases

- `git status` will now show 955 `D` entries for the formerly-tracked
  `.build_*/`, `.stage*`, and `.bak*` files. A dedicated commit
  (`git rm -r <paths>`) is the right next step but is **out of Phase
  0.2 scope** because this phase is not allowed to stage or commit.
- `tools/*/bin/` is still tracked. Phase 0.3 or a later housekeeping
  commit should `git rm --cached` these so `**/[Bb]in/` takes over.
- The two sensitive `appsettings.json.bak_*` files still need an owner
  decision (destroy vs. move to a protected secret vault). Left in
  place deliberately so the owner can inspect them directly.

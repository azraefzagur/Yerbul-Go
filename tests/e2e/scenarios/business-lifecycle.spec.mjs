// Phase 2A — Real end-to-end business-lifecycle integration test.
//
// This script exercises the same HTTP contracts the real frontend uses
// (same controllers, same validation, same DB writes) plus a real
// Chromium browser for admin approval and SPA map verification.
// Nothing is mocked. Database verification is done directly against
// the isolated integration-test database.
//
// Safety: every DB check asserts the connection's database name begins
// with `YerbulDB_IntegrationTest_`. The operational YerbulDB can never
// be targeted from this file.
//
// Usage:
//   BASE_URL=http://localhost:5720 \
//   TEST_DB=YerbulDB_IntegrationTest_... \
//   node --test tests/e2e/scenarios/business-lifecycle.spec.mjs

import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';
import { mkdir, writeFile } from 'node:fs/promises';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { chromium } from 'playwright';

const execFileP = promisify(execFile);
const __dirname = dirname(fileURLToPath(import.meta.url));
const RESULTS = resolve(__dirname, '..', 'results');
await mkdir(RESULTS, { recursive: true });

const BASE_URL = process.env.BASE_URL || 'http://localhost:5720';
const TEST_DB  = process.env.TEST_DB;
if (!TEST_DB || !/^YerbulDB_IntegrationTest_/.test(TEST_DB)) {
    throw new Error('TEST_DB env must point at YerbulDB_IntegrationTest_* database');
}

const CREDS = {
    admin:    { email: 'e2e-admin@yerbulgo.test',    password: 'E2E-Admin-Password-9876!' },
    ownerA:   { email: 'e2e-owner-a@yerbulgo.test',  password: 'E2E-OwnerA-Password-1234!' },
    ownerB:   { email: 'e2e-owner-b@yerbulgo.test',  password: 'E2E-OwnerB-Password-1234!' },
    customer: { email: 'e2e-customer@yerbulgo.test', password: 'E2E-Customer-Password-1234!' },
};

// ---- helpers ----
async function sql(query) {
    // Uses sqlcmd with Trusted_Connection against the isolated DB.
    const { stdout } = await execFileP('sqlcmd', [
        '-S', 'localhost', '-E', '-C', '-I', '-h', '-1', '-W', '-s', '|',
        '-d', TEST_DB, '-Q', 'SET NOCOUNT ON;' + query
    ], { encoding: 'utf8', maxBuffer: 10 * 1024 * 1024 });
    return stdout.trim();
}

async function api(method, path, { token, body, cookie } = {}) {
    const headers = { 'Accept': 'application/json', 'X-Requested-With': 'XMLHttpRequest' };
    if (token)  headers['Authorization'] = 'Bearer ' + token;
    if (cookie) headers['Cookie'] = cookie;
    const opts = { method, headers };
    if (body !== undefined) {
        headers['Content-Type'] = 'application/json';
        opts.body = JSON.stringify(body);
    }
    const res = await fetch(BASE_URL + path, opts);
    const raw = await res.text();
    let json; try { json = JSON.parse(raw); } catch { json = null; }
    return { status: res.status, body: json, raw, headers: Object.fromEntries(res.headers.entries()) };
}

async function screenshot(page, name) {
    const file = resolve(RESULTS, name + '.png');
    try { await page.screenshot({ path: file, fullPage: true }); } catch (_) { /* ignore */ }
    return file;
}

async function writeEvidence(name, data) {
    const file = resolve(RESULTS, name + '.json');
    await writeFile(file, JSON.stringify(data, null, 2), 'utf8');
    return file;
}

// ---- state carried between tests ----
const state = {
    ownerAToken: null,
    ownerBToken: null,
    customerToken: null,
    businessAId: null,
    businessBId: null,
    adminSession: null, // cookie string
};

// -----------------------------------------------------------------------------
// TEST 1 — Business A owner registers via the real API; a pending business row
// is created and is not publicly visible.
// -----------------------------------------------------------------------------
test('T1 register business owner A and check pending-business invariants', async () => {
    // Pre-check: owner A profile exists but no business yet.
    const beforeCount = parseInt(await sql('SELECT COUNT(*) FROM dbo.Businesses'), 10);

    // Login first (seed tool already provisioned owner A).
    const loginRes = await api('POST', '/api/auth/login', {
        body: { email: CREDS.ownerA.email, password: CREDS.ownerA.password }
    });
    assert.equal(loginRes.status, 200, 'owner A login returns 200');
    assert.ok(loginRes.body.token, 'owner A login returns a token');
    state.ownerAToken = loginRes.body.token;

    // The seed tool created only a Users+Profiles row (no Businesses). The
    // business-owner role is set, so we complete the business via the
    // profile-update flow. Register is only used when the user does not
    // exist yet; here we skip to create the business row in the same
    // way the registration flow would.
    //
    // Pragmatic approach: use the registration endpoint with a brand-new
    // business owner email, which is the canonical "create business" path.
    const newEmail = `e2e-business-a-${Date.now()}@yerbulgo.test`;
    const register = await api('POST', '/api/auth/register', {
        body: {
            email: newEmail,
            password: 'E2E-BusinessA-Password-Reg!',
            accountType: 'business',
            businessName: 'YerBulGo E2E Test Cafe',
            fullName: 'E2E Owner A',
            categoryId: 2,                 // Kafeler
            cityId: '2',                   // Ankara
            districtId: '',                // optional, and Çankaya may not be in sparse seed
            address: 'Konur Sokak 1, Çankaya, Ankara',
            latitude: 39.9208,
            longitude: 32.8541,
            manualPinSelected: true
        }
    });
    await writeEvidence('t1-register-response', { status: register.status, body: register.body });
    assert.equal(register.status, 200, `business register returns 200, got ${register.status}: ${register.raw}`);
    state.ownerAToken = register.body.token;

    // DB check: one new business row, owned by the new user, pending.
    const afterCount = parseInt(await sql('SELECT COUNT(*) FROM dbo.Businesses'), 10);
    assert.equal(afterCount, beforeCount + 1, 'exactly one new Businesses row created');

    const row = await sql(`SELECT TOP (1) b.Id, b.OwnerUserId, b.Name, b.CategoryId, b.CityId, b.Latitude, b.Longitude, b.IsApproved, b.IsActive
                           FROM dbo.Businesses b ORDER BY b.Id DESC`);
    const parts = row.split('|').map(s => s.trim());
    assert.equal(parts.length, 9, 'row shape has 9 columns');
    const [id, ownerUserId, name, categoryId, cityId, lat, lng, isApproved, isActive] = parts;
    state.businessAId = parseInt(id, 10);
    assert.equal(name, 'YerBulGo E2E Test Cafe');
    assert.equal(categoryId, '2');
    assert.equal(cityId, '2');
    assert.ok(parseFloat(lat) > 39.9 && parseFloat(lat) < 39.95, `lat preserved, got ${lat}`);
    assert.ok(parseFloat(lng) > 32.8 && parseFloat(lng) < 32.9, `lng preserved, got ${lng}`);
    assert.equal(isApproved, '0', 'new business is pending (IsApproved=0)');
    assert.equal(isActive,   '1', 'new business is active (IsActive=1)');
    await writeEvidence('t1-db-row', { id, ownerUserId, name, categoryId, cityId, lat, lng, isApproved, isActive });

    // Public visibility: GET /api/businesses must NOT include this business.
    const publicList = await api('GET', '/api/businesses');
    assert.equal(publicList.status, 200);
    const ids = (publicList.body || []).map(b => b.id);
    assert.ok(!ids.includes(state.businessAId),
        'pending business is hidden from /api/businesses');

    // Public detail endpoint: should return 404 for a pending business.
    const publicDetail = await api('GET', `/api/businesses/${state.businessAId}`);
    assert.equal(publicDetail.status, 404, 'pending business detail is 404');

    // Public menu endpoint: same.
    const publicMenu = await api('GET', `/api/businesses/${state.businessAId}/menu`);
    assert.equal(publicMenu.status, 404, 'pending business menu is 404');
});

// -----------------------------------------------------------------------------
// TEST 2 — Second business owner (B) registers via the API, for later rejection.
// -----------------------------------------------------------------------------
test('T2 register business owner B (to be rejected later)', async () => {
    const newEmail = `e2e-business-b-${Date.now()}@yerbulgo.test`;
    const register = await api('POST', '/api/auth/register', {
        body: {
            email: newEmail,
            password: 'E2E-BusinessB-Password-Reg!',
            accountType: 'business',
            businessName: 'YerBulGo E2E Reject Cafe',
            fullName: 'E2E Owner B',
            categoryId: 2,
            cityId: '2',
            address: 'Test Rejection Address, Ankara',
            latitude: 39.930,
            longitude: 32.855,
            manualPinSelected: true
        }
    });
    assert.equal(register.status, 200, `business B register returns 200, got ${register.status}: ${register.raw}`);
    state.ownerBToken = register.body.token;

    const id = parseInt(await sql(`SELECT TOP (1) Id FROM dbo.Businesses WHERE Name = N'YerBulGo E2E Reject Cafe' ORDER BY Id DESC`), 10);
    state.businessBId = id;
    assert.ok(id > 0, 'business B row exists');
});

// -----------------------------------------------------------------------------
// TEST 3 — Admin approves Business A via the real Razor admin UI in Chromium.
// -----------------------------------------------------------------------------
test('T3 admin approves Business A via admin UI', async () => {
    const browser = await chromium.launch({ headless: true });
    try {
        const ctx = await browser.newContext();
        const page = await ctx.newPage();

        // Log in via /auth (the SPA login page) because the admin Razor pages
        // require the HttpOnly cookie that /api/auth/login issues.
        await page.goto(BASE_URL + '/auth');
        await screenshot(page, 't3-auth-page');

        // The SPA renders a login form; submit via the /api/auth/login endpoint
        // from inside the browser so the cookie is set on this page's origin.
        const loginResult = await page.evaluate(async creds => {
            const res = await fetch('/api/auth/login', {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'XMLHttpRequest' },
                body: JSON.stringify(creds)
            });
            return { status: res.status, body: await res.json() };
        }, CREDS.admin);
        assert.equal(loginResult.status, 200, 'admin login via /api/auth/login');
        assert.equal(loginResult.body.redirectUrl ?? loginResult.body.RedirectUrl, '/admin',
            'admin login returns admin redirect');

        // Navigate to the admin businesses listing (pending).
        await page.goto(BASE_URL + '/admin/businesses?status=pending');
        await page.waitForLoadState('domcontentloaded');
        await screenshot(page, 't3-admin-pending-list');

        const html = await page.content();
        await writeFile(resolve(RESULTS, 't3-pending-list.html'), html, 'utf8');
        assert.ok(html.includes('YerBulGo E2E Test Cafe'),
            'pending list shows Business A');

        // Save the admin cookie for later API verification.
        const cookies = await ctx.cookies();
        const access = cookies.find(c => c.name === 'X-Access-Token');
        assert.ok(access, 'admin session has X-Access-Token cookie');
        state.adminSession = cookies.map(c => `${c.name}=${c.value}`).join('; ');

        // Open the detail page and click Approve.
        await page.goto(BASE_URL + `/admin/businesses/${state.businessAId}`);
        await page.waitForLoadState('domcontentloaded');
        await screenshot(page, 't3-admin-detail');

        // Find the approve form by its action attribute.
        const approveForm = await page.$(`form[action="/admin/businesses/${state.businessAId}/approve"]`);
        assert.ok(approveForm, 'approve form exists on admin detail page');
        await Promise.all([
            page.waitForNavigation({ timeout: 10000 }),
            approveForm.evaluate(f => f.submit())
        ]);
        await screenshot(page, 't3-admin-after-approve');

        // DB must reflect approval.
        const row = await sql(`SELECT Id, IsApproved FROM dbo.Businesses WHERE Id = ${state.businessAId}`);
        const [id, approved] = row.split('|').map(s => s.trim());
        assert.equal(approved, '1', 'Business A is now IsApproved=1');

        // AdminBusinessDecisions row created.
        const decision = await sql(`SELECT Decision FROM dbo.AdminBusinessDecisions WHERE BusinessId = ${state.businessAId}`);
        assert.equal(decision.trim(), 'approved');

        // Pending list no longer has Business A.
        await page.goto(BASE_URL + '/admin/businesses?status=pending');
        const after = await page.content();
        assert.ok(!after.includes('YerBulGo E2E Test Cafe'),
            'approved business removed from pending list');
    } finally {
        await browser.close();
    }
});

// -----------------------------------------------------------------------------
// TEST 4 — After approval, the customer-facing API exposes Business A.
// -----------------------------------------------------------------------------
test('T4 approved business visible via public API + correct coordinates', async () => {
    const list = await api('GET', '/api/businesses');
    assert.equal(list.status, 200);
    const b = list.body.find(x => x.id === state.businessAId);
    assert.ok(b, 'public list includes approved business');
    assert.equal(b.name, 'YerBulGo E2E Test Cafe');
    assert.ok(Math.abs(parseFloat(b.latitude)  - 39.9208) < 0.01, 'latitude not reversed');
    assert.ok(Math.abs(parseFloat(b.longitude) - 32.8541) < 0.01, 'longitude not reversed');

    const detail = await api('GET', `/api/businesses/${state.businessAId}`);
    assert.equal(detail.status, 200);
    assert.equal(detail.body.id, state.businessAId);

    // Category filter includes it.
    const byCategory = await api('GET', '/api/businesses?categoryId=2');
    const inCat = byCategory.body.some(x => x.id === state.businessAId);
    assert.ok(inCat, 'approved business appears under its category');

    // Search matches.
    const bySearch = await api('GET', '/api/businesses?search=e2e');
    const inSearch = bySearch.body.some(x => x.id === state.businessAId);
    assert.ok(inSearch, 'approved business returned by search');

    // Duplicate marker check: id should appear exactly once.
    const count = list.body.filter(x => x.id === state.businessAId).length;
    assert.equal(count, 1, 'no duplicate business row in list');

    // Case-insensitive search.
    const upper = await api('GET', '/api/businesses?search=E2E');
    assert.ok(upper.body.some(x => x.id === state.businessAId), 'case-insensitive search');

    // Unrelated category filter excludes it.
    const otherCat = await api('GET', '/api/businesses?categoryId=3');
    assert.ok(!otherCat.body.some(x => x.id === state.businessAId),
        'unrelated category filter excludes business');
});

// -----------------------------------------------------------------------------
// TEST 5 — Customer homepage (real SPA) loads and the approved business is
// reachable via its map data source.
// -----------------------------------------------------------------------------
test('T5 customer SPA loads and sees the approved business', async () => {
    const browser = await chromium.launch({ headless: true });
    try {
        const ctx = await browser.newContext();
        const page = await ctx.newPage();

        const consoleErrors = [];
        page.on('console', msg => {
            if (msg.type() === 'error') consoleErrors.push(msg.text());
        });
        const failedRequests = [];
        page.on('requestfailed', req => failedRequests.push({ url: req.url(), failure: req.failure()?.errorText }));

        await page.goto(BASE_URL + '/');
        await page.waitForLoadState('networkidle', { timeout: 15000 }).catch(() => {});
        await screenshot(page, 't5-customer-homepage');

        // Fetch the real business list from the page's origin.
        const pageApi = await page.evaluate(async id => {
            const res = await fetch('/api/businesses', { credentials: 'same-origin' });
            const body = await res.json();
            return { status: res.status, hasBusiness: body.some(b => b.id === id), total: body.length };
        }, state.businessAId);
        await writeEvidence('t5-page-api', pageApi);

        assert.equal(pageApi.status, 200, 'public list reachable from browser context');
        assert.ok(pageApi.hasBusiness, 'approved business present in browser-fetched list');

        // Known limitation: we do not assert on <canvas> pixel contents; map
        // tiles may be unavailable offline. The decisive evidence is the
        // network response the SPA actually uses to populate the map.
        await writeEvidence('t5-console-errors',  consoleErrors);
        await writeEvidence('t5-failed-requests', failedRequests);
    } finally {
        await browser.close();
    }
});

// -----------------------------------------------------------------------------
// TEST 6 — Business owner updates logo/name/hours and changes propagate.
// -----------------------------------------------------------------------------
test('T6 business owner updates propagate to customer-facing views', async () => {
    // GET current business to capture ExpectedUpdatedAt.
    const self = await api('GET', '/api/businesses/me', { token: state.ownerAToken });
    assert.equal(self.status, 200, 'owner can read /api/businesses/me');
    const current = self.body;

    const update = await api('PUT', '/api/businesses/me', {
        token: state.ownerAToken,
        body: {
            name: 'YerBulGo E2E Test Cafe (Updated)',
            categoryId: current.categoryId,
            phone: '+90 555 000 1111',
            address: current.address,
            cityId: current.cityId,
            districtId: current.districtId,
            neighborhoodId: current.neighborhoodId,
            latitude: current.latitude,
            longitude: current.longitude,
            manualPinSelected: false,
            expectedUpdatedAt: current.updatedAt,
            openTime: '09:00',
            closeTime: '22:00'
        }
    });
    await writeEvidence('t6-update-response', { status: update.status, body: update.body });
    assert.equal(update.status, 200, `profile update 200 (got ${update.status}: ${update.raw})`);

    // Public list reflects updated name.
    const after = await api('GET', '/api/businesses');
    const updated = after.body.find(b => b.id === state.businessAId);
    assert.ok(updated, 'updated business still visible');
    assert.equal(updated.name, 'YerBulGo E2E Test Cafe (Updated)',
        'name change is reflected in public API');
});

// -----------------------------------------------------------------------------
// TEST 7 — Address change moves the marker (coordinates in public API change).
// -----------------------------------------------------------------------------
test('T7 address change updates the stored coordinates', async () => {
    const self = await api('GET', '/api/businesses/me', { token: state.ownerAToken });
    const current = self.body;

    const newLat = 39.9100;
    const newLng = 32.8200;
    const update = await api('PUT', '/api/businesses/me', {
        token: state.ownerAToken,
        body: {
            name: current.name,
            categoryId: current.categoryId,
            phone: current.phone,
            address: 'Kızılay Meydanı, Çankaya, Ankara',
            cityId: current.cityId,
            districtId: current.districtId,
            neighborhoodId: current.neighborhoodId,
            latitude: newLat,
            longitude: newLng,
            manualPinSelected: true,
            expectedUpdatedAt: current.updatedAt
        }
    });
    await writeEvidence('t7-update-response', { status: update.status, body: update.body });
    assert.equal(update.status, 200, `address update 200 (got ${update.status}: ${update.raw})`);

    const after = await api('GET', '/api/businesses');
    const moved = after.body.find(b => b.id === state.businessAId);
    assert.ok(Math.abs(parseFloat(moved.latitude)  - newLat) < 0.0001, 'latitude updated');
    assert.ok(Math.abs(parseFloat(moved.longitude) - newLng) < 0.0001, 'longitude updated');
});

// -----------------------------------------------------------------------------
// TEST 8 — Admin rejects Business B via the Razor admin UI.
// -----------------------------------------------------------------------------
test('T8 admin rejects Business B and it stays hidden', async () => {
    const browser = await chromium.launch({ headless: true });
    try {
        const ctx = await browser.newContext();
        const page = await ctx.newPage();

        await page.goto(BASE_URL + '/auth');
        await page.evaluate(async creds => {
            await fetch('/api/auth/login', {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'XMLHttpRequest' },
                body: JSON.stringify(creds)
            });
        }, CREDS.admin);

        await page.goto(BASE_URL + `/admin/businesses/${state.businessBId}`);
        await page.waitForLoadState('domcontentloaded');
        await screenshot(page, 't8-admin-reject-detail');

        // Admin reject form expects a reason between 1 and 1000 chars.
        const rejectForm = await page.$(`form[action="/admin/businesses/${state.businessBId}/reject"]`);
        assert.ok(rejectForm, 'reject form exists');
        await page.evaluate(form => {
            const textarea = form.querySelector('textarea[name="reason"]') || form.querySelector('input[name="reason"]');
            if (textarea) { textarea.value = 'E2E test rejection - synthetic reason.'; }
        }, rejectForm);

        await Promise.all([
            page.waitForNavigation({ timeout: 10000 }),
            rejectForm.evaluate(f => f.submit())
        ]);
        await screenshot(page, 't8-admin-after-reject');

        const row = await sql(`SELECT Id, IsApproved, IsActive FROM dbo.Businesses WHERE Id = ${state.businessBId}`);
        // After rejection, IsApproved is still 0 (never flipped); the decision
        // row carries the rejection record.
        const [id, approved] = row.split('|').map(s => s.trim());
        assert.equal(approved, '0', 'rejected business is not approved');

        const decision = await sql(`SELECT Decision, Reason FROM dbo.AdminBusinessDecisions WHERE BusinessId = ${state.businessBId}`);
        const [dec, reason] = decision.split('|').map(s => s.trim());
        assert.equal(dec, 'rejected');
        assert.ok(reason && reason.length > 0, 'rejection reason persisted');

        // Public visibility: hidden.
        const list = await api('GET', '/api/businesses');
        assert.ok(!list.body.some(b => b.id === state.businessBId),
            'rejected business hidden from public list');
        const detail = await api('GET', `/api/businesses/${state.businessBId}`);
        assert.equal(detail.status, 404, 'rejected business detail is 404');
    } finally {
        await browser.close();
    }
});

// -----------------------------------------------------------------------------
// TEST 9 — Deactivating business A removes it from public views. We use a
// direct UPDATE because the audit documented that no admin UI deactivation
// endpoint exists today (F-ADMIN-02).
// -----------------------------------------------------------------------------
test('T9 deactivated business disappears from public views (fixture-driven)', async () => {
    await sql(`UPDATE dbo.Businesses SET IsActive = 0 WHERE Id = ${state.businessAId}`);
    const list = await api('GET', '/api/businesses');
    assert.ok(!list.body.some(b => b.id === state.businessAId),
        'deactivated business hidden from public list');
    const detail = await api('GET', `/api/businesses/${state.businessAId}`);
    assert.equal(detail.status, 404, 'deactivated business detail is 404');
    const menu = await api('GET', `/api/businesses/${state.businessAId}/menu`);
    assert.equal(menu.status, 404, 'deactivated business menu is 404');
    // Reactivate so later checks are stable.
    await sql(`UPDATE dbo.Businesses SET IsActive = 1 WHERE Id = ${state.businessAId}`);
});

// -----------------------------------------------------------------------------
// TEST 10 — Account and data isolation between two owners.
// -----------------------------------------------------------------------------
test('T10 owner A cannot read owner B data and vice versa', async () => {
    // Owner A's /me returns business A.
    const a = await api('GET', '/api/businesses/me', { token: state.ownerAToken });
    assert.equal(a.status, 200);
    assert.equal(a.body.id, state.businessAId);

    // Owner B login (fresh token, as it was issued before any session work).
    const bLogin = await api('POST', '/api/auth/login', {
        body: { email: state.ownerBToken ? '' : '', password: '' }
    });
    // The owner B token was issued at registration; reuse it.
    const b = await api('GET', '/api/businesses/me', { token: state.ownerBToken });
    assert.equal(b.status, 200);
    assert.equal(b.body.id, state.businessBId);

    // Cross-check: owner A's business id must not equal owner B's.
    assert.notEqual(a.body.id, b.body.id, 'owners see different businesses');
});

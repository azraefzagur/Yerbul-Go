// Execution Phase 3 — transactional email end-to-end against the published
// application, an isolated SQL database and the LOCAL Mailpit sink.
//
// Required environment (set by tests/e2e/run-phase3.ps1):
//   BASE_URL, TEST_DB (YerbulDB_IntegrationTest_*), MAILPIT_API
// Only synthetic *.test recipients are used; Mailpit never relays mail.
import { test, before, after } from 'node:test';
import assert from 'node:assert/strict';
import { mkdir, writeFile } from 'node:fs/promises';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { chromium } from 'playwright';

const here = dirname(fileURLToPath(import.meta.url));
const results = resolve(here, '..', 'results');
const base = process.env.BASE_URL;
const db = process.env.TEST_DB;
const mailpit = (process.env.MAILPIT_API || 'http://127.0.0.1:8025').replace(/\/$/, '');
if (!base) throw new Error('BASE_URL required');
if (!db?.startsWith('YerbulDB_IntegrationTest_')) throw new Error('Isolated TEST_DB required');
if (!/^http:\/\/(127\.0\.0\.1|localhost)(:\d+)?$/.test(mailpit)) throw new Error('MAILPIT_API must be a local address');

const execFileP = promisify(execFile);
async function sql(query) {
  const { stdout } = await execFileP('sqlcmd', ['-S', 'localhost', '-E', '-C', '-I', '-b', '-h', '-1', '-W', '-s', '|', '-d', db, '-Q', 'SET NOCOUNT ON;' + query]);
  return stdout.trim();
}
async function mailsTo(address, expected, timeoutMs = 45000) {
  const until = Date.now() + timeoutMs;
  for (;;) {
    const r = await fetch(`${mailpit}/api/v1/search?query=${encodeURIComponent(`to:"${address}"`)}`);
    const list = (await r.json()).messages || [];
    if (list.length >= expected || Date.now() > until) return list;
    await new Promise((ok) => setTimeout(ok, 500));
  }
}
const message = async (id) => (await fetch(`${mailpit}/api/v1/message/${id}`)).json();
const evidence = {};

const stamp = Date.now();
const adminCreds = { email: 'e2e-admin@yerbulgo.test', password: 'E2E-Admin-Password-9876!' };
const customer = { email: `phase3-customer-${stamp}@yerbulgo.test`, password: 'Phase3-Customer-Password-1234!' };
const ownerAr = { email: `phase3-owner-ar-${stamp}@yerbulgo.test`, password: 'Phase3-Owner-Password-1234!' };
const ownerTr = { email: `phase3-owner-tr-${stamp}@yerbulgo.test`, password: 'Phase3-Owner-Password-5678!' };
let browser, adminPage;

async function registerFromBrowser(body) {
  const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const page = await context.newPage();
  await page.goto(base + '/auth');
  const started = Date.now();
  const res = await page.evaluate(async (b) => {
    const r = await fetch('/api/auth/register', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'XMLHttpRequest' }, body: JSON.stringify(b) });
    return { status: r.status, body: await r.text() };
  }, body);
  return { page, res, elapsedMs: Date.now() - started };
}

async function adminLogin() {
  const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const page = await context.newPage();
  await page.goto(base + '/auth');
  const status = await page.evaluate(async (c) => (await fetch('/api/auth/login', {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(c) })).status, adminCreds);
  assert.equal(status, 200, 'admin login');
  return page;
}

before(async () => {
  browser = await chromium.launch({ headless: true });
  adminPage = await adminLogin();
  await mkdir(results, { recursive: true });
});
after(async () => {
  await writeFile(resolve(results, 'phase3-email-e2e.json'), JSON.stringify({ db, base, mailpit, evidence }, null, 2));
  await browser?.close();
});

test('P3-1 individual registration (en) queues and delivers the Welcome email', async () => {
  const { res, elapsedMs, page } = await registerFromBrowser({ email: customer.email, password: customer.password,
    accountType: 'individual', fullName: 'Phase Three Customer', preferredLang: 'en' });
  assert.equal(res.status, 200, res.body);
  const row = await sql(`SELECT TemplateKey, Language FROM dbo.EmailOutbox WHERE RecipientAddress = N'${customer.email}'`);
  assert.equal(row, 'WelcomeEmail|en', 'outbox row written after commit');
  const lang = await sql(`SELECT PreferredLang FROM dbo.Users WHERE Email = N'${customer.email}'`);
  assert.equal(lang, 'en');
  const mails = await mailsTo(customer.email, 1);
  assert.equal(mails.length, 1, 'exactly one welcome email in Mailpit');
  assert.equal(mails[0].Subject, 'Welcome to YerBulGo!');
  const detail = await message(mails[0].ID);
  assert.ok(detail.HTML.includes(`href="${base}/"`), 'button links to the configured public base URL');
  assert.ok(detail.HTML.includes('Phase Three Customer'));
  assert.ok(detail.Text.includes('Open YerBulGo'), 'plain-text alternative present');
  assert.equal(detail.Inline.length, 1, 'embedded logo');
  evidence.welcome = { registerResponseMs: elapsedMs, subject: mails[0].Subject, mailpitId: mails[0].ID };
  await page.context().close();
});

test('P3-2 business registration (ar) delivers Welcome + BusinessRegistrationReceived in Arabic', async () => {
  const { res, page } = await registerFromBrowser({ email: ownerAr.email, password: ownerAr.password, accountType: 'business',
    businessName: 'مقهى الاختبار Phase3', fullName: 'مالك الاختبار', categoryId: 2, cityId: '2', districtId: '',
    address: 'Konur Sokak 3, Çankaya, Ankara', latitude: 39.9208, longitude: 32.8541, manualPinSelected: true, preferredLang: 'ar' });
  assert.equal(res.status, 200, res.body);
  const mails = await mailsTo(ownerAr.email, 2);
  const subjects = mails.map((m) => m.Subject).sort();
  assert.deepEqual(subjects, ['تلقينا طلب تسجيل نشاطك التجاري', 'مرحبًا بك في YerBulGo!'].sort());
  const received = mails.find((m) => m.Subject === 'تلقينا طلب تسجيل نشاطك التجاري');
  const detail = await message(received.ID);
  assert.ok(detail.HTML.includes('dir="rtl"') && detail.HTML.includes('مقهى الاختبار Phase3'), 'Arabic RTL body with business name');
  evidence.businessReceivedAr = subjects;
  await page.context().close();
});

test('P3-3 admin approval through the admin UI delivers BusinessApproved (ar)', async () => {
  const id = Number(await sql(`SELECT b.Id FROM dbo.Businesses b JOIN dbo.Users u ON u.Id = b.OwnerUserId WHERE u.Email = N'${ownerAr.email}'`));
  assert.ok(id > 0);
  await adminPage.goto(`${base}/admin/businesses/${id}`);
  await Promise.all([adminPage.waitForLoadState('domcontentloaded'),
    adminPage.locator(`form[action="/admin/businesses/${id}/approve"] button[type=submit]`).click()]);
  await adminPage.waitForURL(`**/admin/businesses/${id}`);
  assert.equal(await sql(`SELECT IsApproved FROM dbo.Businesses WHERE Id = ${id}`), '1');
  const mails = await mailsTo(ownerAr.email, 3);
  const approved = mails.find((m) => m.Subject === 'نشاطك التجاري متاح الآن على YerBulGo!');
  assert.ok(approved, 'approval email delivered: ' + mails.map((m) => m.Subject).join(' | '));
  const detail = await message(approved.ID);
  assert.ok(detail.HTML.includes(`${base}/business-profile`), 'dashboard link');
  evidence.businessApproved = { businessId: id, subject: approved.Subject };
  // Rendered email screenshot straight from the local Mailpit message view.
  const view = await browser.newPage({ viewport: { width: 900, height: 900 } });
  await view.goto(`${mailpit}/view/${approved.ID}.html`);
  await view.screenshot({ path: resolve(results, 'phase3-mailpit-business-approved-ar.png'), fullPage: true });
  await view.close();
});

test('P3-4 admin rejection with HTML-like reason delivers an encoded BusinessRejected (tr)', async () => {
  const { res, page } = await registerFromBrowser({ email: ownerTr.email, password: ownerTr.password, accountType: 'business',
    businessName: 'Phase3 Ret Kafe', fullName: 'Ret Sahibi', categoryId: 2, cityId: '2', districtId: '',
    address: 'Konur Sokak 5, Çankaya, Ankara', latitude: 39.9209, longitude: 32.8542, manualPinSelected: true, preferredLang: 'tr' });
  assert.equal(res.status, 200, res.body);
  await page.context().close();
  const id = Number(await sql(`SELECT b.Id FROM dbo.Businesses b JOIN dbo.Users u ON u.Id = b.OwnerUserId WHERE u.Email = N'${ownerTr.email}'`));
  await adminPage.goto(`${base}/admin/businesses/${id}`);
  await adminPage.locator('#rejection-reason').fill('Adres eksik <b>bina no</b> & vergi bilgisi');
  await Promise.all([adminPage.waitForLoadState('domcontentloaded'),
    adminPage.locator(`form[action="/admin/businesses/${id}/reject"] button[type=submit]`).click()]);
  await adminPage.waitForURL(`**/admin/businesses/${id}`);
  const mails = await mailsTo(ownerTr.email, 3);
  const rejected = mails.find((m) => m.Subject === 'İşletme Başvurun Hakkında');
  assert.ok(rejected, 'rejection email delivered: ' + mails.map((m) => m.Subject).join(' | '));
  const detail = await message(rejected.ID);
  assert.ok(detail.HTML.includes('&lt;b&gt;bina no&lt;/b&gt; &amp; vergi bilgisi'), 'reason is HTML-encoded');
  assert.ok(!detail.HTML.includes('<b>bina no</b>'));
  assert.ok(detail.Text.includes('Adres eksik <b>bina no</b> & vergi bilgisi'), 'plain text keeps the literal reason');
  evidence.businessRejected = { businessId: id, subject: rejected.Subject };
  const view = await browser.newPage({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2 });
  await view.goto(`${mailpit}/view/${rejected.ID}.html`);
  await view.screenshot({ path: resolve(results, 'phase3-mailpit-business-rejected-tr-mobile.png'), fullPage: true });
  await view.close();
});

test('P3-5 premium approval delivers PremiumActivated (en) with the subscription end date', async () => {
  const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const page = await context.newPage();
  await page.goto(base + '/auth');
  assert.equal(await page.evaluate(async (c) => (await fetch('/api/auth/login', { method: 'POST',
    headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(c) })).status, customer), 200);
  const status = await page.evaluate(async () => (await fetch('/api/user-premium/me/request', { method: 'POST',
    headers: { 'X-Requested-With': 'XMLHttpRequest' } })).status);
  assert.equal(status, 200, 'premium request accepted');
  const requestId = Number(await sql(`SELECT TOP (1) r.Id FROM dbo.UserPremiumRequests r JOIN dbo.Users u ON u.Id = r.UserId WHERE u.Email = N'${customer.email}' ORDER BY r.Id DESC`));
  await adminPage.goto(base + '/admin/user-premium');
  await Promise.all([adminPage.waitForLoadState('domcontentloaded'),
    adminPage.locator(`form[action="/admin/user-premium/${requestId}/approve"] button`).click()]);
  const mails = await mailsTo(customer.email, 2);
  const premium = mails.find((m) => m.Subject === 'Your Premium benefits have started!');
  assert.ok(premium, 'premium email delivered: ' + mails.map((m) => m.Subject).join(' | '));
  const detail = await message(premium.ID);
  assert.ok(/End date/.test(detail.Text) && /20\d\d/.test(detail.Text), 'end date shown');
  evidence.premiumActivated = { requestId, subject: premium.Subject };
  await context.close();
});

test('P3-6 outbox rows are Sent once, use idempotency keys and contain no secrets', async () => {
  const rows = (await sql(`SELECT TemplateKey + '|' + Status + '|' + CAST(AttemptCount AS varchar(5)) + '|' + ISNULL(IdempotencyKey,'')
    FROM dbo.EmailOutbox WHERE RecipientAddress IN (N'${customer.email}', N'${ownerAr.email}', N'${ownerTr.email}') ORDER BY Sequence`))
    .split(/\r?\n/).filter(Boolean);
  assert.equal(rows.length, 8, rows.join('\n'));
  for (const r of rows) {
    const [, statusText, attempts, key] = r.split('|');
    assert.equal(statusText, 'Sent', r);
    assert.equal(attempts, '1', r);
    assert.ok(key.length > 0, 'idempotency key set: ' + r);
  }
  const leaked = await sql(`SELECT COUNT(*) FROM dbo.EmailOutbox WHERE PayloadJson LIKE N'%Password%' OR PayloadJson LIKE N'%token%'`);
  assert.equal(leaked, '0');
  evidence.outboxRows = rows;
});

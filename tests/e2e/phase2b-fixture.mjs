import assert from 'node:assert/strict';
import { chromium } from 'playwright';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';

const db = process.env.TEST_DB;
if (!db?.startsWith('YerbulDB_IntegrationTest_')) throw new Error('Isolated TEST_DB required');
const base = process.env.BASE_URL || 'http://localhost:5722';
const results = resolve(dirname(fileURLToPath(import.meta.url)), 'results');
const path = resolve(results, 'phase2b-fixture.json');
const execFileP = promisify(execFile);
async function businessIdFor(email) {
  const { stdout } = await execFileP('sqlcmd', ['-S','localhost','-E','-C','-I','-b','-h','-1','-W','-d',db,
    '-Q', `SET NOCOUNT ON;SELECT b.Id FROM dbo.Businesses b JOIN dbo.Users u ON u.Id=b.OwnerUserId WHERE u.Email=N'${email}'`]);
  return Number(stdout.trim());
}
await mkdir(results, { recursive: true });
try {
  const existing = JSON.parse(await readFile(path, 'utf8'));
  if (existing.db === db) { process.stdout.write(`Existing fixture: ${existing.businessA.id}, ${existing.businessB.id}\n`); process.exit(0); }
} catch { /* Create a fresh fixture. */ }

async function register(body) {
  const response = await fetch(base + '/api/auth/register', {
    method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'XMLHttpRequest' },
    body: JSON.stringify(body)
  });
  const result = await response.json();
  assert.equal(response.status, 200, JSON.stringify(result));
  return result;
}

const stamp = Date.now();
const businessPassword = 'Phase2B-Business-Password-1234!';
const customerPassword = 'Phase2B-Customer-Password-1234!';
const businesses = [];
for (const [index, categoryId, latitude, longitude] of [[1, 2, 39.9208, 32.8541], [2, 1, 39.9250, 32.8620]]) {
  const name = `Phase2B ${index === 1 ? 'Cafe' : 'Restaurant'} ${stamp}`;
  const email = `phase2b-owner-${index}-${stamp}@yerbulgo.test`;
  const result = await register({ email, password: businessPassword, accountType: 'business',
    businessName: name, fullName: `Phase2B Owner ${index}`, categoryId, cityId: '2', districtId: '4',
    address: `Synthetic Street ${index}, Cankaya, Ankara`, latitude, longitude, manualPinSelected: true });
  businesses.push({ id: Number(result.businessId) || await businessIdFor(email), email, password: businessPassword, name });
}
const customerBEmail = `phase2b-customer-b-${stamp}@yerbulgo.test`;
await register({ email: customerBEmail, password: customerPassword, accountType: 'individual',
  fullName: 'Phase2B Customer B', cityId: '2', districtId: '4' });

const browser = await chromium.launch({ headless: true });
try {
  const admin = await browser.newContext();
  const page = await admin.newPage();
  await page.goto(base + '/auth');
  const loginStatus = await page.evaluate(async () => (await fetch('/api/auth/login', {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email: 'e2e-admin@yerbulgo.test', password: 'E2E-Admin-Password-9876!' })
  })).status);
  assert.equal(loginStatus, 200);
  for (const business of businesses) {
    assert.ok(business.id > 0);
    await page.goto(base + `/admin/businesses/${business.id}`);
    await page.locator(`form[action="/admin/businesses/${business.id}/approve"] button`).click();
    await page.waitForLoadState('domcontentloaded');
    const publicResponse = await fetch(base + `/api/businesses/${business.id}`);
    assert.equal(publicResponse.status, 200);
  }
  await page.screenshot({ path: resolve(results, 'phase2b-admin-approved.png') });
  await admin.close();
} finally { await browser.close(); }

const fixture = { db, base, businessA: businesses[0], businessB: businesses[1],
  customerA: { email: 'e2e-customer@yerbulgo.test', password: 'E2E-Customer-Password-1234!' },
  customerB: { email: customerBEmail, password: customerPassword } };
await writeFile(path, JSON.stringify(fixture, null, 2));
process.stdout.write(`Created fixture: ${businesses[0].id}, ${businesses[1].id}\n`);

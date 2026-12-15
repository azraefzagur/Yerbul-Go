import assert from 'node:assert/strict';
import { readFile, mkdir, writeFile } from 'node:fs/promises';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { chromium } from 'playwright';

const here = dirname(fileURLToPath(import.meta.url));
export const results = resolve(here, '..', 'results');
export const db = process.env.TEST_DB;
if (!db?.startsWith('YerbulDB_IntegrationTest_')) throw new Error('Isolated TEST_DB required');
export const fixture = JSON.parse(await readFile(resolve(results, 'phase2b-fixture.json'), 'utf8'));
assert.equal(fixture.db, db);
export const base = process.env.BASE_URL || fixture.base;
assert.equal(base, fixture.base);
const execFileP = promisify(execFile);

export async function sql(query) {
  const { stdout } = await execFileP('sqlcmd', ['-S','localhost','-E','-C','-I','-b','-h','-1','-W','-s','|',
    '-d', db, '-Q', 'SET NOCOUNT ON;' + query]);
  return stdout.trim();
}

export async function launchContexts() {
  const browser = await chromium.launch({ headless: true });
  const contexts = {};
  for (const name of ['admin','businessA','businessB','customerA','customerB','anonymous'])
    contexts[name] = await browser.newContext({ viewport: { width: 1440, height: 900 } });
  return { browser, contexts };
}

export async function login(context, credentials) {
  const page = await context.newPage();
  await page.goto(base + '/auth');
  const status = await page.evaluate(async credentials => (await fetch('/api/auth/login', {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(credentials)
  })).status, credentials);
  assert.equal(status, 200, `Login failed for ${credentials.email}`);
  await page.evaluate(() => localStorage.setItem('yerbul:isAuthenticated', 'true'));
  return page;
}

export async function screenshot(page, name) {
  await mkdir(results, { recursive: true });
  const path = resolve(results, name + '.png');
  await page.screenshot({ path, fullPage: true });
  return path;
}

export async function evidence(name, data) {
  await mkdir(results, { recursive: true });
  await writeFile(resolve(results, name + '.json'), JSON.stringify(data, null, 2));
}

export async function coloredPng(browser, color, width=80, height=80) {
  const page = await browser.newPage({ viewport: { width: width+20, height: height+20 } });
  try {
    await page.setContent(`<div id="asset" style="width:${width}px;height:${height}px;background:${color}"></div>`);
    return await page.locator('#asset').screenshot();
  } finally { await page.close(); }
}

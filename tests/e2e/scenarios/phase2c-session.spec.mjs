import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, evidence } from '../helpers/phase2b.mjs';

test('deactivated account loses existing JWT access on the next request', async () => {
  const {browser,contexts} = await launchContexts();
  const log = {};
  const email = fixture.customerB.email;
  try {
    const page = await login(contexts.customerB,fixture.customerB);
    log.before = await page.evaluate(async () => (await fetch('/api/auth/me')).status);
    assert.equal(log.before,200);
    await sql(`UPDATE Users SET IsActive=0 WHERE Email=N'${email}'`);
    log.after = await page.evaluate(async () => (await fetch('/api/auth/me')).status);
    log.favorites = await page.evaluate(async () => (await fetch('/api/me/favorites/businesses')).status);
    assert.equal(log.after,401);
    assert.equal(log.favorites,401);
  } finally {
    await sql(`UPDATE Users SET IsActive=1 WHERE Email=N'${email}'`);
    await evidence('phase2c-session',log);
    await browser.close();
  }
});

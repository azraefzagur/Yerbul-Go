import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('customer preferences persist independently and update in place', async () => {
  const {browser,contexts} = await launchContexts();
  const log = {};
  try {
    for (const [key,credentials,category,budget] of [
      ['customerA',fixture.customerA,2,200],['customerB',fixture.customerB,1,1200]
    ]) {
      const page = await login(contexts[key],credentials);
      await page.goto(base + '/profile');
      await page.getByRole('button',{name:/Tercihlerim/}).click();
      await page.locator('#profile-interests .interest-card').first().waitFor();
      const card = page.locator(`#profile-interests .interest-card[data-id="${category}"]`);
      if (!await card.evaluate(element => element.classList.contains('selected'))) await card.click();
      await page.locator('#profileMonthlyBudgetAmount').fill(String(budget));
      const response = page.waitForResponse(r => r.url().endsWith('/api/auth/me/preferences') && r.request().method() === 'PUT');
      await page.locator('#savePreferencesBtn').click();
      assert.equal((await response).status(),200);
      await page.reload();
      await page.getByRole('button',{name:/Tercihlerim/}).click();
      await page.locator('#profileMonthlyBudgetAmount').waitFor();
      assert.equal(await page.locator('#profileMonthlyBudgetAmount').inputValue(),String(budget));
      log[key] = {category,budget};
      await screenshot(page,`phase2c-${key}-preferences`);
    }
    const rows = await sql(`SELECT u.Email, JSON_VALUE(p.Preferences,'$.monthlyBudgetAmount')
      FROM Users u JOIN Profiles p ON p.UserId=u.Id
      WHERE u.Email IN (N'${fixture.customerA.email}',N'${fixture.customerB.email}') ORDER BY u.Email`);
    assert.match(rows,/200/); assert.match(rows,/1200/);
    log.sql = rows;
  } finally { await evidence('phase2c-preferences',log); await browser.close(); }
});

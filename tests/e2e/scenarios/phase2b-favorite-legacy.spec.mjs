import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('legacy business favorites require explicit import and persistence errors do not show success', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const customer=await login(contexts.customerB,fixture.customerB);
    await customer.evaluate(item=>localStorage.setItem('yerbul:favorites',JSON.stringify([item])),{id:fixture.businessA.id,name:fixture.businessA.name});
    await customer.goto(base+'/profile');
    await customer.getByRole('button',{name:/Kaydettiklerim/}).click();
    await customer.getByRole('button',{name:'Kaydettiğim İşletmeler'}).click();
    await customer.locator('[data-import-legacy-businesses]').waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessA.id}`)),1);
    await screenshot(customer,'phase2b-favorite-legacy-before');
    const importRequest=customer.waitForResponse(r=>r.url().endsWith(`/api/me/favorites/businesses/${fixture.businessA.id}`)&&r.request().method()==='POST');
    await customer.locator('[data-import-legacy-businesses]').click();
    assert.equal((await importRequest).status(),200);
    await customer.locator('.favorite-remove-btn').waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessA.id}`)),2);
    assert.equal(await customer.evaluate(()=>localStorage.getItem('yerbul:favorites')),null);
    await customer.locator('.favorite-remove-btn').click();
    await customer.locator('.profile-empty-state').waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessA.id}`)),1);
    await customer.route(`**/api/me/favorites/businesses/${fixture.businessA.id}`,route=>route.abort('failed'));
    await customer.goto(base+`/business-detail?id=${fixture.businessA.id}`);
    await customer.locator(`[data-favorite-id="${fixture.businessA.id}"]`).click();
    await customer.locator(`[data-favorite-id="${fixture.businessA.id}"][aria-pressed="false"]`).waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessA.id}`)),1);
    await screenshot(customer,'phase2b-favorite-failure');
    log.businessId=fixture.businessA.id;
  } finally {await evidence('phase2b-favorite-legacy',log);await browser.close();}
});

import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('business favorite entry points synchronize across profile, map, category and search', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  try {
    const customer=await login(contexts.customerA,fixture.customerA);
    await customer.goto(base+'/profile');
    await customer.getByRole('button',{name:/Kaydettiklerim/}).click();
    await customer.getByRole('button',{name:'Kaydettiğim İşletmeler'}).click();
    if (await customer.locator('.favorite-remove-btn').count()) await customer.locator('.favorite-remove-btn').click();
    await customer.locator('.profile-empty-state').waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessA.id}`)),0);
    await customer.goto(base+'/');
    const marker=customer.locator(`[data-business-id="${fixture.businessA.id}"]`);
    await marker.locator('.pin-marker').waitFor();
    await customer.evaluate(id=>window.focusBusinessOnMap(id),fixture.businessA.id);
    await customer.waitForFunction(id=>{
      const map=window.mapInstance,element=window.yerbulMapState?.markers?.find(m=>m.getElement().dataset.businessId===String(id))?.getElement();
      if(!map||!element)return false;
      const pin=element.getBoundingClientRect(),view=map.getContainer().getBoundingClientRect();
      return pin.x>=view.x&&pin.x<view.right&&pin.y>=view.y&&pin.y<view.bottom;
    },fixture.businessA.id);
    await marker.locator('.pin-marker').click();
    const mapSave=customer.waitForResponse(r=>r.url().endsWith(`/api/me/favorites/businesses/${fixture.businessA.id}`)&&r.request().method()==='POST');
    await marker.locator('[data-map-favorite-id]').click();
    assert.equal((await mapSave).status(),200);
    await marker.locator('[data-map-favorite-id][aria-pressed="true"]').waitFor();
    await screenshot(customer,'phase2b-favorite-map-popup');
    await customer.goto(base+'/categories?id=2');
    await customer.locator(`[data-favorite-id="${fixture.businessA.id}"][aria-pressed="true"]`).waitFor();
    const categoryRemove=customer.waitForResponse(r=>r.url().endsWith(`/api/me/favorites/businesses/${fixture.businessA.id}`)&&r.request().method()==='DELETE');
    await customer.locator(`[data-favorite-id="${fixture.businessA.id}"]`).click();
    assert.equal((await categoryRemove).status(),200);
    await customer.locator(`[data-favorite-id="${fixture.businessA.id}"][aria-pressed="false"]`).waitFor();
    await customer.goto(base+`/categories?q=${encodeURIComponent(fixture.businessA.name)}`);
    const search=customer.locator('.follow-business-card');
    await search.getByText(fixture.businessA.name).waitFor();
    const searchSave=customer.waitForResponse(r=>r.url().endsWith(`/api/me/favorites/businesses/${fixture.businessA.id}`)&&r.request().method()==='POST');
    await search.locator(`[data-favorite-id="${fixture.businessA.id}"]`).click();
    assert.equal((await searchSave).status(),200);
    await search.locator(`[data-favorite-id="${fixture.businessA.id}"][aria-pressed="true"]`).waitFor();
    await screenshot(customer,'phase2b-favorite-search');
    await search.locator('a[href^="/business-detail"]').click();
    await customer.waitForURL(new RegExp(`business-detail\\?id=${fixture.businessA.id}`));
    await customer.locator(`[data-favorite-id="${fixture.businessA.id}"][aria-pressed="true"]`).waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.Favorites WHERE BusinessId=${fixture.businessA.id}`)),1);
    log.businessId=fixture.businessA.id;
  } finally {await evidence('phase2b-favorite-entries',log);await browser.close();}
});

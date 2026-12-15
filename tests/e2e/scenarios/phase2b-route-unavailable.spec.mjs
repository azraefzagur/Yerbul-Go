import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('saved route editor labels an unavailable stop and prevents saving it', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  let routeId=0, unavailable=false;
  try {
    const customer=await login(contexts.customerA,fixture.customerA);
    const created=await customer.evaluate(async ids=>{const r=await fetch('/api/me/routes',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({name:'Unavailable stop fixture',businessIds:ids})});return {status:r.status,body:await r.json()}},[fixture.businessA.id,fixture.businessB.id]);
    assert.equal(created.status,201); routeId=created.body.id;
    await sql(`UPDATE dbo.Businesses SET IsActive=0 WHERE Id=${fixture.businessB.id}`); unavailable=true;
    await customer.goto(base+'/profile');
    await customer.getByRole('button',{name:/Kaydettiklerim/}).click();
    await customer.getByRole('button',{name:'Kaydettiğim Rotalar'}).click();
    await customer.locator(`[data-open-route="${routeId}"]`).click();
    const editor=customer.locator('.route-editor-backdrop');
    await editor.getByText('Artık kullanılamıyor').waitFor();
    assert.equal(await editor.locator('[data-route-stops] li').count(),2);
    await screenshot(customer,'phase2b-route-unavailable');
    await editor.locator('[data-save]').click();
    await editor.locator('[data-route-error]').getByText('Kullanılamayan durakları çıkarın.').waitFor();
    log.stops=(await customer.evaluate(async id=>await (await fetch(`/api/me/routes/${id}`)).json(),routeId)).stops;
    assert.equal(log.stops[1].isAvailable,false);
  } finally {
    if (unavailable) await sql(`UPDATE dbo.Businesses SET IsActive=1 WHERE Id=${fixture.businessB.id}`);
    if (routeId) await sql(`DELETE FROM dbo.SavedRouteStops WHERE RouteId=${routeId}; DELETE FROM dbo.SavedRoutes WHERE Id=${routeId}`);
    await evidence('phase2b-route-unavailable',log);
    await browser.close();
  }
});

import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('saved route browser editor preserves ordered stops across contexts', async () => {
  const { browser, contexts } = await launchContexts();
  const log = {};
  try {
    const a=await login(contexts.customerA,fixture.customerA);
    const b=await login(contexts.customerB,fixture.customerB);
    await a.goto(base+`/business-detail?id=${fixture.businessA.id}`);
    await a.getByRole('button',{name:'Rotaya Ekle'}).click();
    const editor=a.locator('.route-editor-backdrop');
    await editor.waitFor();
    await editor.locator('[data-route-name]').fill('Phase2B İki Durak');
    await editor.locator('[data-route-business]').selectOption(String(fixture.businessB.id));
    await editor.locator('[data-add-stop]').click();
    assert.equal(await editor.locator('[data-route-stops] li').count(),2);
    const response=a.waitForResponse(r=>r.url().endsWith('/api/me/routes')&&r.request().method()==='POST');
    await editor.locator('[data-save]').click();
    assert.equal((await response).status(),201);
    await editor.waitFor({state:'detached'});
    log.routes=await a.evaluate(async()=>await (await fetch('/api/me/routes')).json());
    assert.equal(log.routes.length,1);
    const id=log.routes[0].id;
    log.route=await a.evaluate(async id=>await (await fetch(`/api/me/routes/${id}`)).json(),id);
    assert.deepEqual(log.route.stops.map(s=>s.id),[fixture.businessA.id,fixture.businessB.id]);
    assert.equal(await sql(`SELECT STRING_AGG(CAST(BusinessId AS VARCHAR(10)),',') WITHIN GROUP (ORDER BY SortOrder) FROM dbo.SavedRouteStops WHERE RouteId=${id}`),`${fixture.businessA.id},${fixture.businessB.id}`);
    assert.equal((await b.evaluate(async()=>await (await fetch('/api/me/routes')).json())).length,0);
    await a.goto(base+'/profile');
    await a.getByRole('button',{name:/Kaydettiklerim/}).click();
    await a.getByRole('button',{name:'Kaydettiğim Rotalar'}).click();
    await a.locator(`[data-open-route="${id}"]`).click();
    await editor.waitFor();
    assert.equal(await editor.locator('[data-route-stops] li').count(),2);
    await screenshot(a,'phase2b-saved-route');
    await editor.locator('[data-close]').click();
    const second=await login(contexts.anonymous,fixture.customerA);
    assert.equal((await second.evaluate(async()=>await (await fetch('/api/me/routes')).json())).length,1);
    a.once('dialog',d=>d.accept());
    const deletion=a.waitForResponse(r=>r.url().endsWith(`/api/me/routes/${id}`)&&r.request().method()==='DELETE');
    await a.locator(`[data-delete-route="${id}"]`).click();
    assert.equal((await deletion).status(),204);
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.SavedRoutes WHERE Id=${id}`)),0);
  } finally { await evidence('phase2b-routes',log); await browser.close(); }
});

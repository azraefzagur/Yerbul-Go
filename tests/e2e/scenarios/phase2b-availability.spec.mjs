import test from 'node:test';
import assert from 'node:assert/strict';
import { base, fixture, launchContexts, login, sql, screenshot, evidence } from '../helpers/phase2b.mjs';

test('visit ranking, 24-hour rule and unavailable business handling', async () => {
  const {browser,contexts}=await launchContexts();
  const log={};
  let unavailable=false;
  try {
    const a=await login(contexts.customerA,fixture.customerA);
    const b=await login(contexts.customerB,fixture.customerB);
    await a.goto(base+`/business-detail?id=${fixture.businessB.id}`);
    await a.locator('#recordVisitBtn').click();
    await a.locator('#recordVisitBtn').getByText('Kaydedildi').waitFor();
    await a.reload();
    await a.locator('#recordVisitBtn').click();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.UserBusinessVisits WHERE BusinessId=${fixture.businessB.id}`)),1);
    await sql(`UPDATE dbo.UserBusinessVisits SET VisitedAt=DATEADD(day,-2,VisitedAt) WHERE BusinessId=${fixture.businessA.id}`);
    await a.goto(base+`/business-detail?id=${fixture.businessA.id}`);
    await a.locator('#recordVisitBtn').click();
    await a.locator('#recordVisitBtn').getByText('Kaydedildi').waitFor();
    assert.equal(Number(await sql(`SELECT COUNT(*) FROM dbo.UserBusinessVisits WHERE BusinessId=${fixture.businessA.id}`)),2);
    log.frequent=await a.evaluate(async()=>await (await fetch('/api/visits/frequent')).json());
    assert.deepEqual(log.frequent.slice(0,2).map(x=>x.business.id),[fixture.businessA.id,fixture.businessB.id]);
    assert.deepEqual(log.frequent.slice(0,2).map(x=>x.visitCount),[2,1]);
    assert.equal((await b.evaluate(async()=>await (await fetch('/api/visits/frequent')).json())).length,0);
    await a.goto(base+'/');
    await a.locator('#frequentVisitsBtn').click();
    await a.locator('#frequentVisitsModalBody').getByText(fixture.businessA.name).waitFor();
    await screenshot(a,'phase2b-frequent-places');
    const saved=await a.evaluate(async ids=>{const r=await fetch('/api/me/routes',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({name:'Availability fixture',businessIds:ids})});return {status:r.status,body:await r.json()}},[fixture.businessA.id,fixture.businessB.id]);
    assert.equal(saved.status,201);
    await sql(`UPDATE dbo.Businesses SET IsActive=0 WHERE Id=${fixture.businessB.id}`); unavailable=true;
    const route=await a.evaluate(async id=>await (await fetch(`/api/me/routes/${id}`)).json(),saved.body.id);
    assert.equal(route.stops[1].isAvailable,false);
    assert.equal(route.stops[1].savedName,fixture.businessB.name);
    const favorite=await a.evaluate(async id=>(await fetch(`/api/me/favorites/businesses/${id}`,{method:'POST'})).status,fixture.businessB.id);
    assert.equal(favorite,404);
    const visit=await a.evaluate(async id=>(await fetch('/api/visits/record',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({businessId:id})})).status,fixture.businessB.id);
    assert.equal(visit,404);
    log.frequentAfter=await a.evaluate(async()=>await (await fetch('/api/visits/frequent')).json());
    assert.ok(!log.frequentAfter.some(x=>x.business.id===fixture.businessB.id));
    await a.evaluate(async id=>fetch(`/api/me/routes/${id}`,{method:'DELETE'}),saved.body.id);
  } finally {
    if (unavailable) await sql(`UPDATE dbo.Businesses SET IsActive=1 WHERE Id=${fixture.businessB.id}`);
    await evidence('phase2b-availability',log);
    await browser.close();
  }
});
